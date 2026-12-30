using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using Forms = System.Windows.Forms;
using EngineMode = Shiyi.TranslationEngine.Mode;

namespace Shiyi;

internal sealed record TranslationPreferences(bool SelectionEnabled = true, bool DictionaryEnabled = true,
    bool OverlayEnabled = true, int FontSize = 16, int PopupWidth = 386,
    string? WebSource = null, string? WebTarget = null, bool AutoTranslate = true, bool SceneAware = true);

public partial class App : Application
{
    private const int ScreenshotHotkeyId = 1;
    private const int InputHotkeyId = 2;
    private string? _inputShortcut;
    private InputTranslationWindow? _inputWindow;
    private CancellationTokenSource? _inputRequest;
    private static readonly string SettingsFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Shiyi");
    private static readonly string SettingsPath = Path.Combine(SettingsFolder, "settings.json");
    private const string StartupRegistryPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string StartupValueName = "拾译";
    private static readonly (string Label, int Seconds)[] SleepOptions =
        [("Sleep30", 30), ("Sleep60", 60), ("Sleep180", 180), ("Sleep300", 300), ("Never", -1)];
    private readonly TranslationEngine _engine = new();
    private readonly OrderedDictionary<(string Language, string Text), string> _recentTranslations = new();
    private readonly SelectedText _selection = new();
    private readonly Stopwatch _modelIdle = new();
    private readonly DispatcherTimer _idleTimer = new(DispatcherPriority.Background);
    private readonly SemaphoreSlim _translationGate = new(1, 1);
    private Mutex? _instance;
    private Forms.NotifyIcon? _tray;
    private Forms.ContextMenuStrip? _trayMenu;
    private Forms.ToolStripMenuItem? _statusItem;
    private MouseGesture? _mouse;
    private MouseGesture.Trigger _mouseTrigger = MouseGesture.Trigger.Default;
    private TranslationPopup? _popup;
    private ModelDownloadWindow? _modelDownload;
    private SettingsWindow? _settingsWindow;
    private CancellationTokenSource? _current;
    private string? _sourceText;
    private bool _screenshotSource;
    private TranslationPreferences _preferences = new();
    private string _language = "简体中文";
    private int _idleSeconds = 300;
    private EngineMode _mode;
    private bool _modeChanged;
    private bool _autoStart;
    private uint _screenshotHotkeyModifiers = Native.ModControl | Native.ModAlt;
    private uint _screenshotHotkeyKey = (uint)Forms.Keys.X;
    private string _screenshotHotkeyDisplay = "Ctrl+Alt+X";
    private bool _hotkeyRegistered;
    private bool _capturingScreenshotHotkey;
    private bool? _activeUsesGpu;
    private string _backendState = "Starting";
    private bool _capturingScreenshot;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        // Share the instance lock with older releases that use the same hotkeys and browser pipe.
        var instance = new Mutex(true, @"Local\RightClickTranslate", out bool first);
        if (!first)
        {
            instance.Dispose();
            Shutdown();
            return;
        }
        _instance = instance;

        LoadSettings();
        if (Ui.Code.Length == 0)
            Ui.Apply(null);
        _idleTimer.Tick += (_, _) => UpdateIdleTimer();
        _popup = new TranslationPopup();
        _popup.SetLanguage(_language);
        _popup.SetAppearance(_preferences.FontSize, _preferences.PopupWidth);
        _popup.Dismissed += HideTranslation;
        _popup.LanguageChanged += ChangeLanguage;

        _trayMenu = new Forms.ContextMenuStrip();
        _statusItem = new Forms.ToolStripMenuItem { Text = Ui.T("Starting"), Enabled = false };
        _trayMenu.Items.Add(_statusItem);
        _trayMenu.Items.Add(new Forms.ToolStripSeparator());
        var inputItem = new Forms.ToolStripMenuItem(Ui.T("Input"), null, (_, _) => ShowInputWindow());
        _trayMenu.Items.Add(inputItem);
        var settingsItem = _trayMenu.Items.Add(Ui.T("Settings"), null, (_, _) => ShowSettings());
        var quitItem = _trayMenu.Items.Add(Ui.T("Quit"), null, (_, _) => Shutdown());
        _trayMenu.Opening += (_, _) =>
        {
            inputItem.Text = Ui.T("Input");
            inputItem.ShortcutKeyDisplayString = _inputShortcut ?? Ui.T("ShortcutBusy");
            settingsItem.Text = Ui.T("Settings");
            quitItem.Text = Ui.T("Quit");
        };
        _tray = new Forms.NotifyIcon
        {
            Icon = System.Drawing.Icon.ExtractIcon(Environment.ProcessPath!, 0, smallIcon: true) ??
                (System.Drawing.Icon)System.Drawing.SystemIcons.Application.Clone(),
            ContextMenuStrip = _trayMenu,
            Text = Ui.T("AppName"),
            Visible = true
        };
        _tray.MouseClick += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left)
                ShowSettings();
        };

        _mouse = new MouseGesture(_popup.Handle);
        _mouse.SetTrigger(_preferences.SelectionEnabled ? _mouseTrigger : null);
        HwndSource.FromHwnd(_popup.Handle).AddHook(ReceiveMouseNotification);
        RegisterScreenshotHotkey();
        const uint modifiers = Native.ModControl | Native.ModAlt | Native.ModNoRepeat;
        if (Native.RegisterHotKey(_popup.Handle, InputHotkeyId, modifiers, (uint)Forms.Keys.T))
            _inputShortcut = "Ctrl+Alt+T";
        else if (Native.RegisterHotKey(_popup.Handle, InputHotkeyId, modifiers | Native.ModShift, (uint)Forms.Keys.T))
            _inputShortcut = "Ctrl+Alt+Shift+T";
        inputItem.ShortcutKeyDisplayString = _inputShortcut ?? Ui.T("ShortcutBusy");

        try { await _mouse.StartAsync(); }
        catch (Win32Exception)
        {
            MessageBox.Show(Ui.T("MouseError"), Ui.T("AppName"), MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
            return;
        }

        _ = SelectedText.PrepareAsync(_popup.Handle);
        StartBrowserBridge();
        _ = Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(_popup.PrepareLayout));
        if (TranslationModel.FindInstalled() is null)
            ShowModelDownload();
        else
            await WarmModelAsync();
        RefreshStatusDisplay();
    }

    private async Task WarmModelAsync()
    {
        var mode = _mode;
        try
        {
            var endpoint = await _engine.PrepareAsync(mode);
            if (_mode != mode)
                return;

            ShowBackend(endpoint);
            _modelIdle.Start();
            UpdateIdleTimer();
        }
        catch (Exception error) when (error is IOException or Win32Exception or InvalidOperationException or TimeoutException or OperationCanceledException)
        {
            // The next gesture retries and reports failures in the translation window.
        }
    }

    private nint ReceiveMouseNotification(nint window, int message, nint parameter, nint target, ref bool handled)
    {
        switch (message)
        {
            case Native.HotkeyMessage when parameter == InputHotkeyId:
                if (!_capturingScreenshotHotkey && !_capturingScreenshot)
                    ShowInputWindow();
                break;
            case Native.HotkeyMessage when parameter == ScreenshotHotkeyId:
                if (!_capturingScreenshotHotkey)
                    CaptureScreenshot();
                break;
            case MouseGesture.TranslateMessage:
                if (_mouse?.PendingGesture(unchecked((uint)parameter)) is { } gesture)
                    TranslateGesture(gesture);
                break;
            case MouseGesture.DismissMessage:
                if (_current is null || !Native.IsTaskbar(target))
                    HideTranslation();
                break;
            case MouseGesture.ScrollMessage:
                _popup?.Scroll(unchecked((int)parameter));
                break;
            default:
                return 0;
        }

        handled = true;
        return 0;
    }

    private async void TranslateGesture(MouseGesture.Gesture gesture)
    {
        if (_popup is null || !gesture.IsPending)
            return;

        using var request = BeginRequest();
        try
        {
            string? text;
            try
            {
                text = await _selection.ReadAsync(gesture, _popup.Handle, request.Token);
                request.Token.ThrowIfCancellationRequested();
                if (string.IsNullOrWhiteSpace(text) || !gesture.TryAccept())
                    return;
            }
            finally { _mouse?.SelectionRead(gesture); }

            _sourceText = text;
            _screenshotSource = false;
            _popup.ShowStatus(Ui.T("Translating") + "…");
            _popup.Present(gesture.Point);
            await TranslateAsync(text, request.Token);
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested) { }
        finally { FinishRequest(request); }
    }

    private async void ChangeLanguage(string language)
    {
        if (_popup is null || _language == language)
            return;

        _language = language;
        _popup.SetLanguage(language);
        _settingsWindow?.SetLanguage(language);
        SaveSettings();
        if (_sourceText is not { } text)
            return;

        using var request = BeginRequest();
        try { await TranslateAsync(text, request.Token); }
        finally { FinishRequest(request); }
    }

    private async void CaptureScreenshot()
    {
        if (_popup is not { } popup || _capturingScreenshot)
            return;

        _capturingScreenshot = true;
        var cursor = Forms.Cursor.Position;
        Task? translation = null;
        try
        {
            HideTranslation();
            await Dispatcher.InvokeAsync(() => { }, DispatcherPriority.Background);
            var bounds = Forms.SystemInformation.VirtualScreen;
            var frame = await Task.Run(() => ScreenshotSelectionWindow.Capture(bounds));
            if (Dispatcher.HasShutdownStarted)
                return;

            var selection = new ScreenshotSelectionWindow(frame, bounds);
            if (selection.ShowDialog() == true && selection.Result is { } image)
                translation = TranslateScreenshotAsync(popup, image, selection.Origin, selection.Anchor);
        }
        catch (OperationCanceledException) when (Dispatcher.HasShutdownStarted) { }
        catch (Exception error) when (error is ExternalException or InvalidOperationException or ArgumentException or OutOfMemoryException)
        {
            if (!Dispatcher.HasShutdownStarted)
            {
                popup.ShowStatus(Ui.T("CaptureFailed"));
                popup.Present(new Native.Point(cursor.X, cursor.Y));
            }
        }
        finally { _capturingScreenshot = false; }
        if (translation is not null)
            await translation;
    }

    private async Task TranslateScreenshotAsync(TranslationPopup popup, BitmapSource image,
        Native.Point origin, Native.Point anchor)
    {
        using var request = BeginRequest();
        try
        {
            popup.ShowStatus(Ui.T("Recognizing"));
            popup.Present(anchor);
            if (!_modelIdle.IsRunning)
                _ = WarmModelAsync();
            var blocks = await Task.Run(() => ScreenshotOcr.ReadAsync(image, request.Token), request.Token);
            request.Token.ThrowIfCancellationRequested();
            if (blocks.Length == 0)
            {
                popup.ShowStatus(Ui.T("NoText"));
                return;
            }

            _screenshotSource = true;
            if (_preferences.OverlayEnabled)
                popup.AttachScreenshot(new ScreenshotOverlay(image, origin, blocks));
            _sourceText = string.Join(Environment.NewLine, blocks.Select(block => block.Text));
            await TranslateAsync(_sourceText, request.Token);
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested) { }
        catch (Exception error) when (error is IOException or Microsoft.ML.OnnxRuntime.OnnxRuntimeException or
            DllNotFoundException or BadImageFormatException or TypeInitializationException or InvalidOperationException or
            ArgumentException or ExternalException or OutOfMemoryException)
        {
            if (!request.IsCancellationRequested)
                popup.ShowStatus(Ui.T("OcrFailed"));
        }
        finally { FinishRequest(request); }
    }

    private async Task TranslateAsync(string text, CancellationToken token)
    {
        var popup = _popup!;
        try
        {
            if (popup.Screenshot is { } screenshot)
            {
                await RunTranslationAsync(async endpoint =>
                {
                    var translations = new Dictionary<string, string>();
                    foreach (var batch in screenshot.Blocks.Select(block => block.Text).Distinct().Chunk(10))
                    {
                        var results = await _engine.TranslateBatchAsync(endpoint, batch, _language, token);
                        token.ThrowIfCancellationRequested();
                        for (int i = 0; i < batch.Length; i++)
                            translations.Add(batch[i], results[i]);
                    }
                    popup.ShowScreenshotResult(screenshot.Blocks.Select(block => translations[block.Text]).ToArray());
                }, popup.ShowStatus, token);
                return;
            }
            if (!_screenshotSource && _preferences.DictionaryEnabled && EnglishDictionary.GetWord(text, _language) is { } word)
            {
                bool traditional = _language == "繁體中文";
                var entry = await Task.Run(() => EnglishDictionary.Lookup(word, traditional), token);
                token.ThrowIfCancellationRequested();
                if (entry is { Meanings.Length: > 0 })
                {
                    popup.ShowDictionary(entry);
                    return;
                }
            }
            var key = (_language, text);
            if (_recentTranslations.TryGetValue(key, out var cached) || TranslationEngine.CanKeepOriginal(text, _language))
            {
                popup.ShowStatus(Ui.T("Translating") + "…");
                popup.Append(cached ?? text);
                popup.Finish();
                return;
            }
            await RunTranslationAsync(endpoint => StreamTranslationAsync(endpoint, text, null, _language, popup.Append, token), popup.ShowStatus, token);
            token.ThrowIfCancellationRequested();
            popup.Finish();
            if (!token.IsCancellationRequested && text.Length <= 2000 && popup.TranslatedText is { Length: > 0 } result)
            {
                if (_recentTranslations.Count >= 64)
                    _recentTranslations.RemoveAt(0);
                _recentTranslations[key] = result;
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (FileNotFoundException error) when (error.FileName == TranslationModel.FileName)
        {
            if (!token.IsCancellationRequested)
            {
                popup.ShowStatus(Ui.T("ModelLoading"));
                ShowModelDownload();
            }
        }
        catch (FileNotFoundException)
        {
            if (!token.IsCancellationRequested)
                popup.ShowStatus(Ui.T("MissingFiles"));
        }
        catch (Exception error) when (error is IOException or InvalidDataException or HttpRequestException or JsonException or TimeoutException or
            Win32Exception or InvalidOperationException or OperationCanceledException)
        {
            if (!token.IsCancellationRequested)
                popup.ShowStatus(Ui.T("Failed"));
        }
    }

    private async Task RunTranslationAsync(Func<TranslationEngine.Endpoint, Task> translate,
        Action<string>? status, CancellationToken token)
    {
        await _translationGate.WaitAsync(token);
        try
        {
            var readiness = _engine.PrepareAsync(_mode);
            if (!readiness.IsCompletedSuccessfully)
                status?.Invoke(Ui.T("ModelLoading"));
            var endpoint = await readiness.WaitAsync(token);
            ShowBackend(endpoint);
            status?.Invoke(Ui.T("Translating") + "…");
            try { await translate(endpoint); }
            catch (Exception error) when (endpoint.UsesGpu && !token.IsCancellationRequested &&
                (error is IOException or TimeoutException or OperationCanceledException ||
                 error is HttpRequestException http && (http.StatusCode is null || (int)http.StatusCode >= 500)))
            {
                status?.Invoke(Ui.T("CpuFallback"));
                endpoint = await _engine.RecoverOnCpuAsync(endpoint).WaitAsync(token);
                ShowBackend(endpoint);
                status?.Invoke(Ui.T("Translating") + "…");
                await translate(endpoint);
            }
        }
        finally
        {
            _modelIdle.Restart();
            _translationGate.Release();
        }
    }

    private async Task StreamTranslationAsync(TranslationEngine.Endpoint endpoint, string text,
        string? source, string target, Action<string> append, CancellationToken token)
    {
        var pending = new StringBuilder();
        bool first = true;
        var refresh = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(50) };
        refresh.Tick += (_, _) => Flush();
        refresh.Start();
        try
        {
            await _engine.TranslateAsync(endpoint, text, target, piece =>
            {
                lock (pending) { pending.Append(piece); }
                if (first)
                {
                    first = false;
                    _ = Dispatcher.InvokeAsync(Flush);
                }
            }, token, source);
            Flush();
        }
        finally { refresh.Stop(); }

        void Flush()
        {
            if (token.IsCancellationRequested || !refresh.IsEnabled)
                return;

            string batch;
            lock (pending)
            {
                if (pending.Length == 0)
                    return;
                batch = pending.ToString();
                pending.Clear();
            }
            append(batch);
        }
    }

    private CancellationTokenSource BeginRequest()
    {
        _idleTimer.Stop();
        _current?.Cancel();
        _browserRequest?.Cancel();
        _current = new CancellationTokenSource();
        RefreshStatusDisplay();
        return _current;
    }

    private void FinishRequest(CancellationTokenSource request)
    {
        if (_current != request)
            return;

        _current = null;
        ApplyModeChange();
        UpdateIdleTimer();
        RefreshStatusDisplay();
    }

    private void ShowInputWindow()
    {
        HideTranslation();
        if (_inputWindow is null)
        {
            var window = new InputTranslationWindow(_language, _preferences.FontSize);
            window.TranslateRequested += TranslateInput;
            window.InputChanged += () => _inputRequest?.Cancel();
            window.Closed += (_, _) =>
            {
                _inputRequest?.Cancel();
                _inputWindow = null;
            };
            _inputWindow = window;
            window.Show();
        }
        _inputWindow.FocusInput();
    }

    private async void TranslateInput(string text, string? source, string target)
    {
        if (_inputWindow is not { } window)
            return;

        _inputRequest?.Cancel();
        _browserRequest?.Cancel();
        using var request = new CancellationTokenSource();
        _inputRequest = request;
        _idleTimer.Stop();
        RefreshStatusDisplay();
        window.BeginTranslation(Ui.T("Translating") + "…");
        try
        {
            if (TranslationEngine.CanKeepOriginal(text, target, source))
                window.Append(text);
            else
                await RunTranslationAsync(endpoint =>
                    StreamTranslationAsync(endpoint, text, source, target, window.Append, request.Token),
                    status => { if (!request.IsCancellationRequested) window.BeginTranslation(status); }, request.Token);
            request.Token.ThrowIfCancellationRequested();
            window.FinishTranslation();
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested) { }
        catch (FileNotFoundException error) when (!request.IsCancellationRequested && error.FileName == TranslationModel.FileName)
        {
            window.FinishTranslation(Ui.T("DownloadFirst"));
            ShowModelDownload();
        }
        catch (Exception error) when (error is IOException or InvalidDataException or HttpRequestException or JsonException or
            TimeoutException or Win32Exception or InvalidOperationException or OperationCanceledException)
        {
            if (!request.IsCancellationRequested)
                window.FinishTranslation(Ui.T("Failed"));
        }
        finally
        {
            if (_inputRequest == request)
            {
                _inputRequest = null;
                ApplyModeChange();
                UpdateIdleTimer();
                RefreshStatusDisplay();
            }
        }
    }

    private void ShowSettings()
    {
        if (_settingsWindow is not null)
        {
            if (_settingsWindow.WindowState == WindowState.Minimized)
                _settingsWindow.WindowState = WindowState.Normal;
            _settingsWindow.Activate();
            return;
        }

        bool modelInstalled = TranslationModel.FindInstalled() is not null;
        var window = new SettingsWindow(_mode, _idleSeconds, _autoStart, GetCurrentStatus(modelInstalled),
            modelInstalled, _screenshotHotkeyDisplay, SleepOptions, _mouseTrigger, _language, _preferences);
        window.LanguageChanged += ChangeLanguage;
        window.InputTranslationRequested += ShowInputWindow;
        window.DisplayLanguageChanged += code =>
        {
            Ui.Apply(code);
            SaveSettings();
            _popup?.SetLanguage(_language);
            UpdateSettingsLabels(window);
            RefreshStatusDisplay();
            if (_tray is not null)
                _tray.Text = Ui.T("AppName");
        };
        window.PreferencesChanged += preferences =>
        {
            _preferences = preferences;
            _mouse?.SetTrigger(preferences.SelectionEnabled ? _mouseTrigger : null);
            _popup?.SetAppearance(preferences.FontSize, preferences.PopupWidth);
            SaveSettings();
        };
        window.ModeChanged += ChangeMode;
        window.IdleSecondsChanged += ChangeIdleSeconds;
        window.AutoStartChanged += ChangeAutoStart;
        window.MouseTriggerChanged += ChangeMouseTrigger;
        window.ModelDownloadRequested += ShowModelDownload;
        window.ScreenshotHotkeyChanged += ChangeScreenshotHotkey;
        window.ScreenshotHotkeyCaptureChanged += SetScreenshotHotkeyCapture;
        window.Closed += (_, _) =>
        {
            _settingsWindow = null;
            SetScreenshotHotkeyCapture(false);
        };
        _settingsWindow = window;
        UpdateSettingsLabels(window);
        window.Show();
    }

    private void UpdateSettingsLabels(SettingsWindow window)
    {
        window.SetBrowserConnected(BrowserConnected);
        window.InputShortcutHint.Text = _inputShortcut == null ? Ui.T("InputBusy") : Ui.Format("InputKeys", _inputShortcut);
        window.SetScreenshotHotkey(_screenshotHotkeyDisplay,
            _hotkeyRegistered ? Ui.T("ShortcutDefault") : Ui.Format("ShortcutError", _screenshotHotkeyDisplay));
    }

    private void ChangeMouseTrigger(MouseGesture.Trigger trigger)
    {
        if (trigger == _mouseTrigger)
            return;

        _mouseTrigger = trigger;
        _mouse?.SetTrigger(_preferences.SelectionEnabled ? trigger : null);
        SaveSettings();
    }

    private void ChangeMode(EngineMode mode)
    {
        if (_mode == mode)
            return;

        _mode = mode;
        _modeChanged = true;
        SaveSettings();
        ApplyModeChange();
        RefreshStatusDisplay();
    }

    private void ChangeIdleSeconds(int seconds)
    {
        if (_idleSeconds == seconds)
            return;

        _idleSeconds = seconds;
        SaveSettings();
        UpdateIdleTimer();
        RefreshStatusDisplay();
        if (_idleSeconds < 0 && !IsTranslating && !_modelIdle.IsRunning)
            _ = WarmModelAsync();
    }

    private void ChangeAutoStart(bool enabled)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(StartupRegistryPath, writable: true)
                ?? throw new IOException("无法访问 Windows 启动设置。");
            if (enabled)
                key.SetValue(StartupValueName, $"\"{Environment.ProcessPath}\"", RegistryValueKind.String);
            else
                key.DeleteValue(StartupValueName, throwOnMissingValue: false);
            _autoStart = enabled;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            MessageBox.Show(Ui.T("StartError"), Ui.T("AppName"), MessageBoxButton.OK, MessageBoxImage.Error);
            _settingsWindow?.SetAutoStart(_autoStart);
        }
    }

    private string GetCurrentStatus(bool modelInstalled)
    {
        if (!modelInstalled)
            return Ui.T("NoModel");
        if (IsTranslating)
            return Ui.T("Translating");

        string mode = _mode switch
        {
            EngineMode.Auto => Ui.T("AutoMode"),
            EngineMode.Cpu => Ui.T("CpuMode"),
            EngineMode.Gpu => Ui.T("GpuMode"),
            _ => Ui.T("AutoMode")
        };
        if (_activeUsesGpu is bool usesGpu && (_mode == EngineMode.Auto || usesGpu != (_mode == EngineMode.Gpu)))
            mode += $" ({(usesGpu ? "GPU" : "CPU")})";
        return $"{mode} · {Ui.T(_backendState)}";
    }

    private string GetTrayStatus(bool modelInstalled)
    {
        if (!modelInstalled)
            return Ui.T("NoModel");
        if (IsTranslating)
            return Ui.T("Translating");
        if (_backendState == "Sleeping")
            return Ui.T("Sleeping");
        if (_activeUsesGpu is not bool usesGpu)
            return Ui.T("Starting");

        string device = usesGpu ? "GPU" : "CPU";
        return _mode == EngineMode.Auto ? $"{Ui.T("Auto")} · {device}" : device;
    }

    private void RegisterScreenshotHotkey()
    {
        if (_popup is null)
            return;

        _hotkeyRegistered = Native.RegisterHotKey(_popup.Handle, ScreenshotHotkeyId,
            _screenshotHotkeyModifiers | Native.ModNoRepeat, _screenshotHotkeyKey);
    }

    private void SetScreenshotHotkeyCapture(bool capturing)
    {
        if (_popup is null || _capturingScreenshotHotkey == capturing)
            return;

        _capturingScreenshotHotkey = capturing;
        if (capturing)
        {
            if (_hotkeyRegistered)
                Native.UnregisterHotKey(_popup.Handle, ScreenshotHotkeyId);
            _hotkeyRegistered = false;
        }
        else if (!_hotkeyRegistered)
        {
            RegisterScreenshotHotkey();
            if (!_hotkeyRegistered)
                _settingsWindow?.SetScreenshotHotkey(_screenshotHotkeyDisplay,
                    Ui.Format("ShortcutError", _screenshotHotkeyDisplay));
        }
    }

    private void ChangeScreenshotHotkey(uint modifiers, uint key, string display)
    {
        if (_popup is null)
            return;

        _capturingScreenshotHotkey = false;
        if (_hotkeyRegistered)
        {
            if (modifiers == _screenshotHotkeyModifiers && key == _screenshotHotkeyKey)
            {
                _settingsWindow?.SetScreenshotHotkey(_screenshotHotkeyDisplay, Ui.T("ShortcutActive"));
                return;
            }

            Native.UnregisterHotKey(_popup.Handle, ScreenshotHotkeyId);
            _hotkeyRegistered = false;
        }

        if (!Native.RegisterHotKey(_popup.Handle, ScreenshotHotkeyId,
            modifiers | Native.ModNoRepeat, key))
        {
            RegisterScreenshotHotkey();
            string status = _hotkeyRegistered
                ? Ui.Format("ShortcutKept", display)
                : Ui.Format("ShortcutError", display);
            _settingsWindow?.SetScreenshotHotkey(_screenshotHotkeyDisplay, status);
            return;
        }

        _screenshotHotkeyModifiers = modifiers;
        _screenshotHotkeyKey = key;
        _screenshotHotkeyDisplay = display;
        _hotkeyRegistered = true;
        SaveSettings();
        _settingsWindow?.SetScreenshotHotkey(display, Ui.T("ShortcutActive"));
    }

    private void RefreshStatusDisplay()
    {
        bool modelInstalled = TranslationModel.FindInstalled() is not null;
        if (_statusItem is not null)
            _statusItem.Text = $"{Ui.T("Status")} · {GetTrayStatus(modelInstalled)}";
        _settingsWindow?.RefreshStatus(GetCurrentStatus(modelInstalled), modelInstalled);
    }

    private void ApplyModeChange()
    {
        if (!_modeChanged || IsTranslating || Dispatcher.HasShutdownStarted)
            return;

        _modeChanged = false;
        _idleTimer.Stop();
        _modelIdle.Reset();
        ShowBackend(null);
        _ = WarmModelAsync();
    }

    private void ShowBackend(TranslationEngine.Endpoint? endpoint, bool sleeping = false)
    {
        if (_modeChanged)
            return;

        if (sleeping)
        {
            _backendState = "Sleeping";
            _activeUsesGpu = null;
        }
        else if (endpoint is not null)
        {
            _backendState = "Ready";
            _activeUsesGpu = endpoint.UsesGpu;
        }
        else
        {
            _backendState = "Starting";
            _activeUsesGpu = null;
        }
        RefreshStatusDisplay();
    }

    private void ShowModelDownload()
    {
        if (_modelDownload is not null)
        {
            if (_modelDownload.WindowState == WindowState.Minimized)
                _modelDownload.WindowState = WindowState.Normal;
            _modelDownload.Activate();
            return;
        }

        var window = new ModelDownloadWindow();
        if (window.IsReady && _settingsWindow is not null)
            window.Owner = _settingsWindow;
        window.Downloaded += () =>
        {
            RefreshStatusDisplay();
            _ = WarmModelAsync();
        };
        window.Closed += (_, _) =>
        {
            _modelDownload = null;
            if (!window.IsReady)
                Dispatcher.BeginInvoke(new Action(Shutdown));
        };
        _modelDownload = window;
        window.Show();
    }

    private void UpdateIdleTimer()
    {
        _idleTimer.Stop();
        if (Dispatcher.HasShutdownStarted || IsTranslating || !_modelIdle.IsRunning || _idleSeconds < 0)
            return;

        var remaining = TimeSpan.FromSeconds(_idleSeconds) - _modelIdle.Elapsed;
        if (remaining <= TimeSpan.Zero)
        {
            if (_engine.ReleaseIdleModel())
            {
                _recentTranslations.Clear();
                _modelIdle.Reset();
                ShowBackend(null, sleeping: true);
                return;
            }

            remaining = TimeSpan.FromSeconds(1);
        }

        _idleTimer.Interval = remaining;
        _idleTimer.Start();
    }

    private void HideTranslation()
    {
        _current?.Cancel();
        _sourceText = null;
        _popup?.Conceal();
    }

    private void LoadSettings()
    {
        _autoStart = ReadAutoStartSetting();
        try
        {
            if (!File.Exists(SettingsPath))
                return;

            using var settings = JsonDocument.Parse(File.ReadAllText(SettingsPath));
            var root = settings.RootElement;
            var language = root;
            if (root.ValueKind == JsonValueKind.Object)
            {
                root.TryGetProperty("Language", out language);
                if (root.TryGetProperty("UiLanguage", out var ui) && ui.ValueKind == JsonValueKind.String)
                    Ui.Apply(ui.GetString());
                if (root.TryGetProperty("IdleSeconds", out var idle) && idle.ValueKind == JsonValueKind.Number &&
                    idle.TryGetInt32(out int seconds) && Array.Exists(SleepOptions, option => option.Seconds == seconds))
                    _idleSeconds = seconds;
                if (root.TryGetProperty("Backend", out var backend) && backend.ValueKind == JsonValueKind.String &&
                    Enum.TryParse<EngineMode>(backend.GetString(), out var mode) && Enum.IsDefined(mode))
                    _mode = mode;
                if (root.TryGetProperty("MouseTriggerButton", out var mouseButton) && mouseButton.ValueKind == JsonValueKind.String &&
                    Enum.TryParse<MouseGesture.Button>(mouseButton.GetString(), out var button) && Enum.IsDefined(button))
                    _mouseTrigger = _mouseTrigger with { Button = button };
                if (root.TryGetProperty("MouseHoldMilliseconds", out var holdTime) && holdTime.ValueKind == JsonValueKind.Number &&
                    holdTime.TryGetInt32(out int hold) && hold is >= MouseGesture.MinimumHold and <= MouseGesture.MaximumHold &&
                    (hold - MouseGesture.MinimumHold) % MouseGesture.HoldStep == 0)
                    _mouseTrigger = _mouseTrigger with { HoldMilliseconds = hold };
                if (root.TryGetProperty("ScreenshotHotkeyModifiers", out var modifiers) && modifiers.ValueKind == JsonValueKind.Number &&
                    modifiers.TryGetUInt32(out uint savedModifiers) &&
                    root.TryGetProperty("ScreenshotHotkeyKey", out var key) && key.ValueKind == JsonValueKind.Number &&
                    key.TryGetUInt32(out uint savedKey) &&
                    root.TryGetProperty("ScreenshotHotkeyDisplay", out var display) && display.ValueKind == JsonValueKind.String &&
                    display.GetString() is { Length: > 0 } savedDisplay && IsValidScreenshotHotkey(savedModifiers, savedKey))
                {
                    _screenshotHotkeyModifiers = savedModifiers;
                    _screenshotHotkeyKey = savedKey;
                    _screenshotHotkeyDisplay = savedDisplay;
                }
            }

            if (language.ValueKind == JsonValueKind.String && language.GetString() is { } saved &&
                Array.IndexOf(TranslationPopup.Languages, saved) >= 0)
                _language = saved;
            _preferences = ReadPreferences(root);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException) { }
    }

    private static TranslationPreferences ReadPreferences(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("Preferences", out var value) ||
            value.Deserialize<TranslationPreferences>() is not { } preferences)
            return new();
        return preferences with
        {
            FontSize = Math.Clamp(preferences.FontSize, 13, 22),
            PopupWidth = preferences.PopupWidth is 330 or 386 or 460 ? preferences.PopupWidth : 386
        };
    }

    internal static TranslationPreferences LoadBrowserPreferences()
    {
        try
        {
            using var settings = JsonDocument.Parse(File.ReadAllText(SettingsPath));
            return ReadPreferences(settings.RootElement);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException) { return new(); }
    }

    private static bool ReadAutoStartSetting()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(StartupRegistryPath);
            string? command = key?.GetValue(StartupValueName) as string;
            return string.Equals(command?.Trim('"'), Environment.ProcessPath, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            return false;
        }
    }

    private static bool IsValidScreenshotHotkey(uint modifiers, uint key)
    {
        const uint allowed = Native.ModControl | Native.ModAlt | Native.ModShift | Native.ModWin;
        return (modifiers & allowed) != 0 && (modifiers & ~allowed) == 0 && key is > 0 and <= 255;
    }

    private void SaveSettings()
    {
        try
        {
            Directory.CreateDirectory(SettingsFolder);
            string pending = SettingsPath + ".tmp";
            File.WriteAllText(pending, JsonSerializer.Serialize(new
            {
                UiLanguage = Ui.Code,
                Language = _language,
                Preferences = _preferences,
                IdleSeconds = _idleSeconds,
                Backend = _mode.ToString(),
                MouseTriggerButton = _mouseTrigger.Button.ToString(),
                MouseHoldMilliseconds = _mouseTrigger.HoldMilliseconds,
                ScreenshotHotkeyModifiers = _screenshotHotkeyModifiers,
                ScreenshotHotkeyKey = _screenshotHotkeyKey,
                ScreenshotHotkeyDisplay = _screenshotHotkeyDisplay
            }));
            File.Move(pending, SettingsPath, overwrite: true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _browserBridgeStop.Cancel();
        if (_popup is not null && _hotkeyRegistered)
            Native.UnregisterHotKey(_popup.Handle, ScreenshotHotkeyId);
        if (_popup is not null && _inputShortcut is not null)
            Native.UnregisterHotKey(_popup.Handle, InputHotkeyId);
        _inputRequest?.Cancel();
        _idleTimer.Stop();
        _current?.Cancel();
        _mouse?.Dispose();
        _engine.Dispose();
        if (_tray is not null)
        {
            _tray.Visible = false;
            _tray.Icon?.Dispose();
            _tray.Dispose();
        }
        _trayMenu?.Dispose();
        _instance?.ReleaseMutex();
        _instance?.Dispose();
        base.OnExit(e);
    }
}
