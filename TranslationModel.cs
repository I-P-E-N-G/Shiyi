using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace Shiyi;

internal static class TranslationModel
{
    internal const string FileName = "Hy-MT3-1.8B-Q4_K_M.gguf";
    internal const long FileSize = 1_348_432_160;
    private const string DownloadUrl =
        "https://modelscope.cn/models/Tencent-Hunyuan/Hy-MT3-1.8B-GGUF/resolve/master/" + FileName;
    private const string Sha256 = "BAE6E591103654FF43EF0DE7D1492F6E6DF1F955505F6BB2CC52E86FC399A942";
    private const int BufferSize = 128 * 1024;
    private static readonly string ModelDirectory = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "Model"));
    private static readonly TimeSpan StallTimeout = TimeSpan.FromSeconds(45);
    private static readonly HttpClient Http = new()
    {
        Timeout = Timeout.InfiniteTimeSpan,
        DefaultRequestHeaders =
        {
            UserAgent = { new("Shiyi", typeof(TranslationModel).Assembly.GetName().Version?.ToString()) }
        }
    };

    internal static string? FindInstalled()
    {
        var model = new FileInfo(Path.Combine(ModelDirectory, FileName));
        if (model.Exists && model.Length == FileSize)
            return model.FullName;

        var legacy = new FileInfo(Path.Combine(AppContext.BaseDirectory, "Model", FileName));
        return legacy.Exists && legacy.Length == FileSize ? legacy.FullName : null;
    }

    internal static async Task DownloadAsync(IProgress<long> progress, CancellationToken cancellation)
    {
        Directory.CreateDirectory(ModelDirectory);
        string destination = Path.Combine(ModelDirectory, FileName);
        string pending = destination + ".download";
        await using var output = new FileStream(pending, FileMode.OpenOrCreate, FileAccess.ReadWrite,
            FileShare.Delete, BufferSize, useAsync: true);
        if (output.Length > FileSize)
            output.SetLength(0);

        // A partial download stays local between runs. Verify the entire file, including the old prefix.
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[BufferSize];
        long downloaded = output.Length;
        progress.Report(downloaded);
        while (output.Position < downloaded)
        {
            int count = await output.ReadAsync(buffer, cancellation).ConfigureAwait(false);
            if (count == 0)
                throw new EndOfStreamException();
            hash.AppendData(buffer.AsSpan(0, count));
        }

        if (downloaded < FileSize)
        {
            using var stall = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
            var token = stall.Token;
            stall.CancelAfter(StallTimeout);
            using var request = new HttpRequestMessage(HttpMethod.Get, DownloadUrl);
            if (downloaded > 0)
                request.Headers.Range = new RangeHeaderValue(downloaded, null);

            using var response = await Http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
            if (response.StatusCode == HttpStatusCode.RequestedRangeNotSatisfiable)
                output.SetLength(0);
            response.EnsureSuccessStatusCode();
            if (response.StatusCode == HttpStatusCode.PartialContent)
            {
                var range = response.Content.Headers.ContentRange;
                if (range?.From != downloaded || range.To != FileSize - 1 || range.Length != FileSize)
                {
                    output.SetLength(0);
                    throw new InvalidDataException("Unexpected model byte range.");
                }
            }
            else if (downloaded > 0)
            {
                // Some mirrors ignore Range and return a complete response.
                output.SetLength(0);
                downloaded = 0;
                hash.GetHashAndReset();
                progress.Report(0);
            }
            if (response.Content.Headers.ContentLength is long length && length != FileSize - downloaded)
                throw new InvalidDataException("Unexpected model download size.");

            await using var source = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
            var refresh = Stopwatch.StartNew();
            while (true)
            {
                stall.CancelAfter(StallTimeout);
                int count = await source.ReadAsync(buffer, token).ConfigureAwait(false);
                if (count == 0)
                    break;

                downloaded += count;
                if (downloaded > FileSize)
                {
                    output.SetLength(0);
                    throw new InvalidDataException("Unexpected model download size.");
                }
                await output.WriteAsync(buffer.AsMemory(0, count), token).ConfigureAwait(false);
                hash.AppendData(buffer.AsSpan(0, count));
                if (refresh.ElapsedMilliseconds >= 120)
                {
                    progress.Report(downloaded);
                    refresh.Restart();
                }
            }
        }

        if (downloaded < FileSize)
            throw new EndOfStreamException("Model download interrupted.");
        if (Convert.ToHexString(hash.GetHashAndReset()) != Sha256)
        {
            output.SetLength(0);
            throw new InvalidDataException("Model download verification failed.");
        }
        await output.FlushAsync(cancellation).ConfigureAwait(false);
        cancellation.ThrowIfCancellationRequested();
        File.Move(pending, destination, overwrite: true);
    }
}
