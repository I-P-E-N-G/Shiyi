using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using EngineMode = Shiyi.TranslationEngine.Mode;

namespace Shiyi;

public partial class SettingsWindow : Window
{
    private bool _initializing = true;
    private bool _capturingHotkey;
    private string _screenshotHotkeyDisplay;
    private static readonly int[] PopupWidths = [330, 386, 460];

    internal event Action<string>? LanguageChanged;
    internal event Action<string>? DisplayLanguageChanged;
    internal event Action<TranslationPreferences>? PreferencesChanged;
    internal event Action<EngineMode>? ModeChanged;
    internal event Action<int>? IdleSecondsChanged;
    internal event Action<bool>? AutoStartChanged;
    internal event Action<MouseGesture.Trigger>? MouseTriggerChanged;
    internal event Action? ModelDownloadRequested;
    internal event Action? InputTranslationRequested;
    internal event Action<uint, uint, string>? ScreenshotHotkeyChanged;
    internal event Action<bool>? ScreenshotHotkeyCaptureChanged;

    internal SettingsWindow(EngineMode mode, int idleSeconds, bool autoStart, string status,
        bool modelInstalled, string screenshotHotkeyDisplay, (string Label, int Seconds)[] sleepOptions,
        MouseGesture.Trigger mouseTrigger, string language, TranslationPreferences preferences)
    {
        InitializeComponent();
        MaxHeight = SystemParameters.WorkArea.Height;
        foreach (var (code, name) in Ui.Languages)
        {
            var item = new ComboBoxItem { Content = name, Tag = code };
            UiLanguageBox.Items.Add(item);
            item.IsSelected = code == Ui.Code;
        }
        Ui.AddLanguages(LanguageBox);
        SetLanguage(language);
        SelectionToggle.IsChecked = preferences.SelectionEnabled;
        DictionaryToggle.IsChecked = preferences.DictionaryEnabled;
        OverlayToggle.IsChecked = preferences.OverlayEnabled;
        AutoTranslateToggle.IsChecked = preferences.AutoTranslate;
        SceneAwareToggle.IsChecked = preferences.SceneAware;
        SetWebLanguages(WebSourceBox, "Detect", preferences.WebSource);
        SetWebLanguages(WebTargetBox, "UseGeneral", preferences.WebTarget);
        FontSlider.Value = preferences.FontSize;
        foreach (string key in new[] { "Compact", "Standard", "Wide" })
            WidthBox.Items.Add(Ui.Option(key, null));
        WidthBox.SelectedIndex = Array.IndexOf(PopupWidths, preferences.PopupWidth);
        PreviewCard.Width = preferences.PopupWidth - 28;
        _screenshotHotkeyDisplay = screenshotHotkeyDisplay;
        ScreenshotHotkeyBox.Text = screenshotHotkeyDisplay;
        AutoStartToggle.IsChecked = autoStart;
        AutoMode.IsChecked = mode == EngineMode.Auto;
        CpuMode.IsChecked = mode == EngineMode.Cpu;
        GpuMode.IsChecked = mode == EngineMode.Gpu;
        foreach (var (label, seconds) in sleepOptions)
            SleepTimeBox.Items.Add(Ui.Option(label, seconds));
        SleepTimeBox.SelectedIndex = Array.FindIndex(sleepOptions, option => option.Seconds == idleSeconds);
        var buttons = Enum.GetValues<MouseGesture.Button>();
        foreach (var button in buttons)
            MouseTriggerBox.Items.Add(Ui.Option(button.ToString(), button));
        MouseTriggerBox.SelectedIndex = Array.IndexOf(buttons, mouseTrigger.Button);
        MouseHoldSlider.Minimum = MouseGesture.MinimumHold;
        MouseHoldSlider.Maximum = MouseGesture.MaximumHold;
        MouseHoldSlider.TickFrequency = MouseHoldSlider.SmallChange = MouseHoldSlider.LargeChange = MouseGesture.HoldStep;
        MouseHoldSlider.Value = mouseTrigger.HoldMilliseconds;
        _initializing = false;
        UpdateModeDescription(mode);
        RefreshStatus(status, modelInstalled);
    }

    private void OpenInputTranslation(object sender, RoutedEventArgs e) => InputTranslationRequested?.Invoke();

    private static void SetWebLanguages(ComboBox box, string defaultLabel, string? language)
    {
        box.Items.Add(Ui.Option("UseExtension", null));
        box.Items.Add(Ui.Option(defaultLabel, ""));
        Ui.AddLanguages(box);
        box.SelectedIndex = language is null ? 0 : language == "" ? 1 : 2 + Array.IndexOf(TranslationPopup.Languages, language);
    }

    private void UiLanguageChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_initializing || UiLanguageBox.SelectedItem is not ComboBoxItem { Tag: string code } || code == Ui.Code)
            return;
        DisplayLanguageChanged?.Invoke(code);
        UpdateModeDescription(CpuMode.IsChecked == true ? EngineMode.Cpu :
            GpuMode.IsChecked == true ? EngineMode.Gpu : EngineMode.Auto);
    }

    internal void SetLanguage(string language) => LanguageBox.SelectedValue = language;

    private void LanguageSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_initializing && LanguageBox.SelectedValue is string language)
            LanguageChanged?.Invoke(language);
    }

    private void PreferenceChanged(object sender, RoutedEventArgs e)
    {
        if (_initializing || WidthBox.SelectedIndex < 0)
            return;
        int width = PopupWidths[WidthBox.SelectedIndex];
        PreviewCard.Width = width - 28;
        PreferencesChanged?.Invoke(new TranslationPreferences(
            SelectionToggle.IsChecked == true, DictionaryToggle.IsChecked == true, OverlayToggle.IsChecked == true,
            (int)FontSlider.Value, width, WebSourceBox.SelectedValue as string, WebTargetBox.SelectedValue as string,
            AutoTranslateToggle.IsChecked == true, SceneAwareToggle.IsChecked == true));
    }

    internal void RefreshStatus(string status, bool modelInstalled)
    {
        StatusText.Text = status;
        StatusDot.Fill = modelInstalled ? (Brush)new BrushConverter().ConvertFromString("#39A879")! :
            (Brush)new BrushConverter().ConvertFromString("#D39A3A")!;
        ModelStatusText.Text = modelInstalled ? Ui.T("Installed") : Ui.T("NotInstalled");
        DownloadModelButton.Visibility = modelInstalled ? Visibility.Collapsed : Visibility.Visible;
    }

    internal void SetAutoStart(bool enabled) => AutoStartToggle.IsChecked = enabled;

    internal void SetBrowserConnected(bool connected) =>
        BrowserConnectionText.Text = connected ? Ui.T("Connected") : Ui.T("Waiting");

    internal void SetScreenshotHotkey(string display, string status)
    {
        _capturingHotkey = false;
        _screenshotHotkeyDisplay = display;
        ScreenshotHotkeyBox.Text = display;
        CaptureHotkeyButton.Content = Ui.T("Edit");
        HotkeyStatusText.Text = status;
    }

    private void Navigate(object sender, RoutedEventArgs e)
    {
        if (_initializing)
            return;
        CancelHotkeyCapture();
        PageTitle.SetBinding(TextBlock.TextProperty, new System.Windows.Data.Binding(nameof(RadioButton.Content)) { Source = sender });
        PageScroll.ScrollToTop();
    }

    private void AutoStartClicked(object sender, RoutedEventArgs e)
    {
        if (!_initializing)
            AutoStartChanged?.Invoke(AutoStartToggle.IsChecked == true);
    }

    private void ModeSelectionChanged(object sender, RoutedEventArgs e)
    {
        if (_initializing || sender is not RadioButton { Tag: string tag } ||
            !Enum.TryParse<EngineMode>(tag, out var mode))
            return;

        UpdateModeDescription(mode);
        ModeChanged?.Invoke(mode);
    }

    private void UpdateModeDescription(EngineMode mode) => ModeDescription.Text = mode switch
    {
        EngineMode.Auto => Ui.T("AutoHint"),
        EngineMode.Cpu => Ui.T("CpuHint"),
        EngineMode.Gpu => Ui.T("GpuHint"),
        _ => string.Empty
    };

    private void SleepTimeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_initializing && SleepTimeBox.SelectedItem is ComboBoxItem { Tag: int seconds })
            IdleSecondsChanged?.Invoke(seconds);
    }

    private void MouseTriggerChangedInSettings(object sender, RoutedEventArgs e)
    {
        if (MouseTriggerBox?.SelectedItem is not ComboBoxItem { Tag: MouseGesture.Button button })
            return;

        if (sender == MouseTriggerBox)
            SideButtonHint.Visibility = button is MouseGesture.Button.Back or MouseGesture.Button.Forward
                ? Visibility.Visible : Visibility.Collapsed;

        if (!_initializing)
            MouseTriggerChanged?.Invoke(new MouseGesture.Trigger(button, (int)MouseHoldSlider.Value));
    }

    private void BeginHotkeyCapture(object sender, RoutedEventArgs e)
    {
        _capturingHotkey = true;
        ScreenshotHotkeyBox.Text = Ui.T("ShortcutPrompt");
        CaptureHotkeyButton.Content = Ui.T("Listening");
        HotkeyStatusText.Text = Ui.T("ShortcutHelp");
        ScreenshotHotkeyCaptureChanged?.Invoke(true);
        Keyboard.Focus(ScreenshotHotkeyBox);
    }

    private void CaptureHotkeyKeyDown(object sender, KeyEventArgs e)
    {
        if (!_capturingHotkey)
            return;

        e.Handled = true;
        Key key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key == Key.Escape && Keyboard.Modifiers == ModifierKeys.None)
        {
            CancelHotkeyCapture();
            return;
        }
        if (IsModifierKey(key))
            return;

        uint modifiers = GetNativeModifiers(Keyboard.Modifiers);
        int virtualKey = KeyInterop.VirtualKeyFromKey(key);
        if (modifiers == 0 || virtualKey is <= 0 or > 255)
        {
            HotkeyStatusText.Text = Ui.T("ShortcutInvalid");
            return;
        }

        string display = FormatHotkey(modifiers, key);
        _capturingHotkey = false;
        ScreenshotHotkeyChanged?.Invoke(modifiers, (uint)virtualKey, display);
    }

    private void HotkeyInputLostFocus(object sender, KeyboardFocusChangedEventArgs e) => CancelHotkeyCapture();

    private void ResetScreenshotHotkey(object sender, RoutedEventArgs e)
    {
        CancelHotkeyCapture();
        ScreenshotHotkeyChanged?.Invoke(Native.ModControl | Native.ModAlt,
            (uint)KeyInterop.VirtualKeyFromKey(Key.X), "Ctrl+Alt+X");
    }

    private void CancelHotkeyCapture()
    {
        if (!_capturingHotkey)
            return;

        _capturingHotkey = false;
        ScreenshotHotkeyBox.Text = _screenshotHotkeyDisplay;
        CaptureHotkeyButton.Content = Ui.T("Edit");
        HotkeyStatusText.Text = Ui.T("Cancelled");
        ScreenshotHotkeyCaptureChanged?.Invoke(false);
    }

    private static bool IsModifierKey(Key key) => key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or
        Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin;

    private static uint GetNativeModifiers(ModifierKeys modifiers)
    {
        uint result = 0;
        if ((modifiers & ModifierKeys.Control) != 0) result |= Native.ModControl;
        if ((modifiers & ModifierKeys.Alt) != 0) result |= Native.ModAlt;
        if ((modifiers & ModifierKeys.Shift) != 0) result |= Native.ModShift;
        if ((modifiers & ModifierKeys.Windows) != 0) result |= Native.ModWin;
        return result;
    }

    private static string FormatHotkey(uint modifiers, Key key)
    {
        string prefix = (modifiers & Native.ModControl) != 0 ? "Ctrl+" : "";
        if ((modifiers & Native.ModAlt) != 0) prefix += "Alt+";
        if ((modifiers & Native.ModShift) != 0) prefix += "Shift+";
        if ((modifiers & Native.ModWin) != 0) prefix += "Win+";
        string name = (int)key >= (int)Key.D0 && (int)key <= (int)Key.D9
            ? ((int)key - (int)Key.D0).ToString()
            : key switch
            {
                Key.Return => "Enter",
                Key.Escape => "Esc",
                Key.Back => "Backspace",
                Key.PageUp => "Page Up",
                Key.PageDown => "Page Down",
                _ => key.ToString()
            };
        return prefix + name;
    }

    private void DownloadModel(object sender, RoutedEventArgs e) => ModelDownloadRequested?.Invoke();

    private void DragWindow(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed && FindButton(e.OriginalSource as DependencyObject) is null)
            DragMove();
    }

    private static ButtonBase? FindButton(DependencyObject? element)
    {
        while (element is not null)
        {
            if (element is ButtonBase button)
                return button;
            element = VisualTreeHelper.GetParent(element);
        }
        return null;
    }

    private void MinimizeSettings(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void CloseSettings(object sender, RoutedEventArgs e) => Close();
}
