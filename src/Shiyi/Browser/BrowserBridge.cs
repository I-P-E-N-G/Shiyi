using System;
using System.Buffers.Binary;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Security.Principal;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Shiyi;

internal static class BrowserBridge
{
    private static readonly string PipeName = GetPipeName();
    private const int MaxFrame = 512 * 1024;
    internal const int MaxText = 12_000;
    internal sealed record Request(string? Text, string? Target, string[]? Texts = null, string? Source = null,
        string? Kind = null, PageContext? Context = null);
    internal sealed record PageContext(string Role, string Title, string Nearby);
    internal sealed record Reply(string? Translation = null, string? Error = null, string[]? Translations = null, string? Code = null);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private static string GetPipeName()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return $"Shiyi.BrowserTranslation.v1.{identity.User!.Value}";
    }

    // Use the same allowlist as the browser, pinned to the copy embedded at build time.
    private static bool IsAllowedOrigin(string origin)
    {
        using var manifest = typeof(BrowserBridge).Assembly.GetManifestResourceStream("com.shiyi.translation.json");
        if (manifest is null) return false;
        using var document = JsonDocument.Parse(manifest);
        return document.RootElement.GetProperty("allowed_origins").EnumerateArray()
            .Any(item => item.ValueEquals(origin));
    }

    [STAThread]
    public static int Main(string[] args)
    {
        if (args.Length != 0 && args[0].StartsWith("chrome-extension://", StringComparison.Ordinal))
            return IsAllowedOrigin(args[0]) ? RunHostAsync().GetAwaiter().GetResult() : 1;

        var app = new App();
        app.InitializeComponent();
        return app.Run();
    }

    private static async Task<int> RunHostAsync()
    {
        using var input = Console.OpenStandardInput();
        using var output = Console.OpenStandardOutput();
        while (await HandleMessageAsync(input, output)) { }
        return 0;
    }

    private static async Task<bool> HandleMessageAsync(Stream input, Stream output)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        var token = timeout.Token;
        Reply reply;
        bool keepOpen = false;
        try
        {
            var request = await ReadAsync<Request>(input, token);
            if (request.Kind == "preferences")
            {
                var preferences = App.LoadBrowserPreferences();
                await WriteAsync(output, new
                {
                    source = preferences.WebSource, target = preferences.WebTarget, preferences.AutoTranslate, preferences.SceneAware
                }, token);
                return false;
            }
            if (request.Kind == "status")
            {
                await MonitorDesktopAsync(input, output, token);
                return false;
            }
            keepOpen = request.Kind == "page";
            if (Validate(request) is { } error)
                reply = error;
            else
            {
                using var pipe = new NamedPipeClientStream(".", PipeName, PipeDirection.InOut,
                    PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                try { await pipe.ConnectAsync(300, token); }
                catch (TimeoutException)
                {
                    using var desktop = Process.Start(new ProcessStartInfo(Environment.ProcessPath!)
                    {
                        UseShellExecute = true
                    });
                    await pipe.ConnectAsync(8000, token);
                }
                await WriteAsync(pipe, request, token);
                reply = await ReadAsync<Reply>(pipe, token);
            }
        }
        catch (EndOfStreamException) when (!keepOpen) { return false; }
        catch (OperationCanceledException)
        {
            reply = new Reply(Error: "翻译等待超时，请重试。");
        }
        catch (Exception failure) when (failure is IOException or TimeoutException or JsonException or
            UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            reply = new Reply(Error: "无法连接拾译，请打开桌面软件后重试。", Code: "offline");
        }

        try { await WriteAsync(output, reply, CancellationToken.None); }
        catch (IOException) { return false; }
        return keepOpen;
    }

    private static async Task<int> MonitorDesktopAsync(Stream input, Stream output, CancellationToken token)
    {
        using var pipe = new NamedPipeClientStream(".", PipeName + ".status", PipeDirection.InOut,
            PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        try
        {
            await pipe.ConnectAsync(500, token);
            var signal = new byte[1];
            await pipe.ReadExactlyAsync(signal, token);
            await WriteAsync(output, new { connected = true }, token);
            await Task.WhenAny(pipe.ReadAsync(signal).AsTask(), input.ReadAsync(new byte[1]).AsTask());
        }
        catch (Exception error) when (error is TimeoutException or IOException or OperationCanceledException or UnauthorizedAccessException)
        {
            try { await WriteAsync(output, new { connected = false }, CancellationToken.None); }
            catch (IOException) { return 1; }
        }
        return 0;
    }

    internal static async Task ServeStatusAsync(Action<int> change, CancellationToken stop)
    {
        while (!stop.IsCancellationRequested)
        {
            var pipe = new NamedPipeServerStream(PipeName + ".status", PipeDirection.InOut,
                NamedPipeServerStream.MaxAllowedServerInstances, PipeTransmissionMode.Byte,
                PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
            try { await pipe.WaitForConnectionAsync(stop).ConfigureAwait(false); }
            catch (OperationCanceledException) when (stop.IsCancellationRequested)
            {
                pipe.Dispose();
                return;
            }
            _ = TrackStatusAsync(pipe, change, stop);
        }
    }

    private static async Task TrackStatusAsync(NamedPipeServerStream pipe, Action<int> change, CancellationToken stop)
    {
        using (pipe)
        {
            change(1);
            try
            {
                await pipe.WriteAsync(new byte[] { 1 }, stop).ConfigureAwait(false);
                await pipe.ReadAsync(new byte[1], stop).ConfigureAwait(false);
            }
            catch (Exception error) when (error is IOException or OperationCanceledException) { }
            finally { change(-1); }
        }
    }

    internal static async Task ServeAsync(Func<Request, CancellationToken, Task<Reply>> translate, CancellationToken stop)
    {
        while (!stop.IsCancellationRequested)
        {
            using var pipe = new NamedPipeServerStream(PipeName, PipeDirection.InOut, 2, PipeTransmissionMode.Byte,
                PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
            try
            {
                await pipe.WaitForConnectionAsync(stop).ConfigureAwait(false);
                using var requestScope = CancellationTokenSource.CreateLinkedTokenSource(stop);
                requestScope.CancelAfter(TimeSpan.FromSeconds(5));
                var request = await ReadAsync<Request>(pipe, requestScope.Token).ConfigureAwait(false);
                requestScope.CancelAfter(TimeSpan.FromMinutes(3));
                var reply = Validate(request);
                if (reply is null)
                {
                    // Each pipe carries one batch. EOF cancels that batch if the browser closes.
                    Task<int> disconnected = pipe.ReadAsync(new byte[1], requestScope.Token).AsTask();
                    var work = translate(request, requestScope.Token);
                    if (await Task.WhenAny(work, disconnected).ConfigureAwait(false) == disconnected)
                        requestScope.Cancel();
                    reply = await work.ConfigureAwait(false);
                }
                await WriteAsync(pipe, reply, requestScope.Token).ConfigureAwait(false);
                requestScope.Cancel();
            }
            catch (Exception failure) when (failure is IOException or OperationCanceledException or JsonException)
            {
                // The browser can close its connection while the model is running.
            }
        }
    }

    private static Reply? Validate(Request request)
    {
        if (request.Context is { } context && (request.Texts is null ||
            context.Role is not ("标签栏" or "导航栏" or "操作按钮" or "标题" or "正文") ||
            context.Title is not { Length: <= 80 } || context.Nearby is not { Length: <= 160 }))
            return new(Error: "网页上下文格式不正确。");
        if (request.Texts is { } texts)
            return texts.Length is < 1 or > 10 || texts.Any(string.IsNullOrWhiteSpace) ||
                texts.Sum(text => text.Length) > MaxText ? new(Error: "网页翻译批次超过大小限制。") : null;
        return string.IsNullOrWhiteSpace(request.Text) || request.Text.Length > MaxText
            ? new(Error: "请选择 1 至 12,000 字符的文本。") : null;
    }

    private static async Task<T> ReadAsync<T>(Stream input, CancellationToken token)
    {
        var header = new byte[4];
        await input.ReadExactlyAsync(header, token).ConfigureAwait(false);
        int length = BinaryPrimitives.ReadInt32LittleEndian(header);
        if (length is <= 0 or > MaxFrame)
            throw new IOException("Invalid browser message length.");
        var frame = new byte[length];
        await input.ReadExactlyAsync(frame, token).ConfigureAwait(false);
        return JsonSerializer.Deserialize<T>(frame, JsonOptions) ?? throw new JsonException("Empty browser message.");
    }

    private static async Task WriteAsync<T>(Stream output, T message, CancellationToken token)
    {
        var payload = JsonSerializer.SerializeToUtf8Bytes(message, JsonOptions);
        if (payload.Length > MaxFrame)
            throw new IOException("Browser message exceeded the size limit.");
        var header = new byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(header, payload.Length);
        await output.WriteAsync(header, token).ConfigureAwait(false);
        await output.WriteAsync(payload, token).ConfigureAwait(false);
        await output.FlushAsync(token).ConfigureAwait(false);
    }
}
