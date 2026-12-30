using System;
using System.ComponentModel;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;

namespace Shiyi;

public partial class App
{
    private readonly CancellationTokenSource _browserBridgeStop = new();
    private CancellationTokenSource? _browserRequest;
    private int _connectedBrowsers;
    private bool IsTranslating => _current is not null || _browserRequest is not null || _inputRequest is not null;

    private void StartBrowserBridge()
    {
        _ = BrowserBridge.ServeAsync(TranslateFromPipe, _browserBridgeStop.Token);
        _ = BrowserBridge.ServeAsync(TranslateFromPipe, _browserBridgeStop.Token);
        _ = BrowserBridge.ServeStatusAsync(ChangeBrowserConnections, _browserBridgeStop.Token);
    }

    private bool BrowserConnected => Volatile.Read(ref _connectedBrowsers) > 0;

    private void ChangeBrowserConnections(int delta)
    {
        Interlocked.Add(ref _connectedBrowsers, delta);
        if (!Dispatcher.HasShutdownStarted)
            _ = Dispatcher.BeginInvoke(new Action(() => _settingsWindow?.SetBrowserConnected(BrowserConnected)));
    }

    private Task<BrowserBridge.Reply> TranslateFromPipe(BrowserBridge.Request request, CancellationToken token) =>
        Dispatcher.InvokeAsync(() => TranslateFromBrowserAsync(request, token), DispatcherPriority.Normal, token).Task.Unwrap();

    private async Task<BrowserBridge.Reply> TranslateFromBrowserAsync(BrowserBridge.Request request, CancellationToken token)
    {
        string language = request.Target ?? _language;
        if (Array.IndexOf(TranslationPopup.Languages, language) < 0)
            return new(Error: "拾译暂不支持该目标语言。");
        if (request.Source is { } original && Array.IndexOf(TranslationPopup.Languages, original) < 0)
            return new(Error: "拾译暂不支持该原文语言。");
        if (request.Source == language)
            return new(Translation: request.Text, Translations: request.Texts);
        if (IsTranslating)
            return new(Error: "拾译正在处理另一条翻译，请稍后重试。", Code: "busy");
        if (TranslationModel.FindInstalled() is null)
            return new(Error: "翻译模型尚未下载完成，请在拾译桌面端查看。", Code: "model");

        using var source = CancellationTokenSource.CreateLinkedTokenSource(token);
        _browserRequest = source;
        _idleTimer.Stop();
        RefreshStatusDisplay();
        try
        {
            if (request.Texts is { } texts)
            {
                string[]? translations = null;
                await RunTranslationAsync(async endpoint =>
                {
                    translations = await _engine.TranslateBatchAsync(endpoint, texts, language, source.Token, request.Source,
                        _preferences.SceneAware ? request.Context : null);
                }, status: null, source.Token);
                return new(Translations: translations);
            }

            var result = new StringBuilder();
            await RunTranslationAsync(endpoint =>
            {
                result.Clear();
                return _engine.TranslateAsync(endpoint, request.Text!.Trim(), language,
                    piece => result.Append(piece), source.Token, request.Source);
            }, status: null, source.Token);
            return result.Length == 0
                ? new(Error: "模型未返回译文，请重试。")
                : new(Translation: result.ToString());
        }
        catch (OperationCanceledException) when (source.IsCancellationRequested)
        {
            // A desktop selection preempts the current page batch. The live tab can retry it.
            if (!token.IsCancellationRequested && request.Kind == "page")
                return new(Error: "拾译正在处理另一条翻译，请稍后重试。", Code: "busy");
            return new(Error: "翻译已取消。");
        }
        catch (Exception error) when (error is IOException or InvalidDataException or HttpRequestException or JsonException or
            TimeoutException or Win32Exception or InvalidOperationException or OperationCanceledException)
        {
            return new(Error: "翻译暂时失败，请重试。");
        }
        finally
        {
            _browserRequest = null;
            ApplyModeChange();
            UpdateIdleTimer();
            RefreshStatusDisplay();
        }
    }
}
