using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using RapidOcrNet;
using SkiaSharp;

namespace Shiyi;

internal sealed record ScreenshotBlock(string Text, Rect Bounds, double LineHeight, Color Background, Color Ink);

internal static class ScreenshotOcr
{
    private static RapidOcr? _idleOcr;
    private static readonly Timer ReleaseTimer = new(_ => Interlocked.Exchange(ref _idleOcr, null)?.Dispose());

    private static async Task<OcrResult> DetectAsync(SKBitmap bitmap, CancellationToken cancellation)
    {
        // Only an idle instance can be borrowed or released by the timer.
        var ocr = Interlocked.Exchange(ref _idleOcr, null);
        try
        {
            if (ocr is null)
            {
                var models = RapidOcrModelSet.PPOCRv6Small;
                var root = AppContext.BaseDirectory;
                ocr = new RapidOcr();
                ocr.InitModels(models with
                {
                    DetModelPath = Path.Combine(root, models.DetModelPath),
                    ClsModelPath = Path.Combine(root, models.ClsModelPath),
                    RecModelPath = Path.Combine(root, models.RecModelPath),
                    KeysPath = Path.Combine(root, models.KeysPath)
                }, numThread: Math.Clamp(Environment.ProcessorCount / 4, 1, 4));
            }
            // RapidOCR scales up the short side. A fixed 480px target can magnify a single
            // line by an order of magnitude, spending most of the time in the detector.
            int shortSide = Math.Min(bitmap.Width, bitmap.Height);
            var options = RapidOcrOptions.PPOCRv6 with
            {
                DoAngle = false,
                LimitSideLen = Math.Clamp(shortSide * 3 / 2, 128, 480),
                RecMaxDegreeOfParallelism = Environment.ProcessorCount >= 8 ? 2 : 1
            };
            var result = await ocr.DetectAsync(bitmap, options, cancellationToken: cancellation).ConfigureAwait(false);
            if (result.TextBlocks.Length == 0 && options.LimitSideLen < 480)
                result = await ocr.DetectAsync(bitmap, options with { LimitSideLen = 480 },
                    cancellationToken: cancellation).ConfigureAwait(false);
            Interlocked.Exchange(ref _idleOcr, ocr)?.Dispose();
            ReleaseTimer.Change(30_000, Timeout.Infinite);
            return result;
        }
        catch
        {
            ocr?.Dispose();
            throw;
        }
    }

    internal static async Task<ScreenshotBlock[]> ReadAsync(BitmapSource source, CancellationToken cancellation)
    {
        cancellation.ThrowIfCancellationRequested();
        // A screen capture is already in BGRA byte order, with an unused alpha channel.
        var image = source.Format == PixelFormats.Bgr32 ? source : new FormatConvertedBitmap(source, PixelFormats.Bgr32, null, 0);
        using var bitmap = new SKBitmap(image.PixelWidth, image.PixelHeight, SKColorType.Bgra8888, SKAlphaType.Opaque);
        image.CopyPixels(new Int32Rect(0, 0, image.PixelWidth, image.PixelHeight),
            bitmap.GetPixels(), bitmap.ByteCount, bitmap.RowBytes);

        var result = await DetectAsync(bitmap, cancellation).ConfigureAwait(false);
        var blocks = new List<ScreenshotBlock>();
        foreach (var line in result.TextBlocks)
        {
            cancellation.ThrowIfCancellationRequested();
            var text = line.Text.Trim();
            if (!text.Any(char.IsLetter) || (text.StartsWith('@') && !text.Any(char.IsWhiteSpace)))
                continue;

            var points = line.BoxPoints;
            var box = new Rect(new Point(points.Min(p => p.X), points.Min(p => p.Y)),
                new Point(points.Max(p => p.X), points.Max(p => p.Y)));
            box.Intersect(new Rect(0, 0, bitmap.Width, bitmap.Height));
            if (box.Width < 4 || box.Height < 4)
                continue;

            // Keep high-confidence short labels (e.g. 是 / 否) and headings at the crop edge.
            bool fragment = text.Length == 1 || (box.Width < bitmap.Width * .18 &&
                (box.Left <= 1 || box.Right >= bitmap.Width - 1));
            if (result.TextBlocks.Length > 1 && fragment &&
                line.CharScores is { Length: > 0 } scores && scores.Average() < .85)
                continue;

            var (background, ink) = SampleColors(bitmap, box);
            // Other columns can interleave adjacent lines in OCR reading order.
            int previous = StartsItem(text) ? -1 : blocks.FindLastIndex(b =>
                box.Top - b.Bounds.Bottom <= box.Height * .4 && box.Top >= b.Bounds.Bottom - box.Height * .25 &&
                Math.Abs(b.Bounds.Left - box.Left) < box.Height * .55 &&
                Math.Abs(b.LineHeight - box.Height) < box.Height * .25 &&
                b.Bounds.Width >= Math.Max(box.Width * .8, box.Height * 10) && b.Background == background &&
                !b.Text.StartsWith('#') && (box.Width >= b.Bounds.Width * .5 || !EndsSentence(b.Text)));
            if (previous < 0)
            {
                blocks.Add(new(text, box, box.Height, background, ink));
                continue;
            }

            var paragraph = blocks[previous];
            blocks[previous] = paragraph with
            {
                Text = JoinLines(paragraph.Text, text),
                Bounds = Rect.Union(paragraph.Bounds, box)
            };
        }
        return blocks.ToArray();
    }

    private static bool StartsItem(string text) =>
        text[0] is '#' or '•' or '●' or '▪' or '◆' or '※' || text.StartsWith("- ", StringComparison.Ordinal) ||
        (text.Length > 1 && char.IsAsciiDigit(text[0]) && text[1] is '.' or ')' or '、');

    private static bool EndsSentence(string text) => text[^1] is '.' or '!' or '?' or ':' or '。' or '！' or '？' or '：';

    private static string JoinLines(string first, string second)
    {
        static bool IsCjk(char c) => c is >= '\u2e80' and <= '\u30ff' or >= '\u3400' and <= '\u9fff'
            or >= '\uf900' and <= '\ufaff' or >= '\uff01' and <= '\uff9f';

        if (first[^1] == '\u00ad')
            return first[..^1] + second;
        bool join = (IsCjk(first[^1]) && IsCjk(second[0])) ||
            (first.Length > 1 && first[^1] == '-' && char.IsLetter(first[^2]) && char.IsLetter(second[0])) ||
            second[0] is ',' or '.' or '，' or '。' or '、' or '！' or '？';
        return join ? first + second : first + " " + second;
    }

    private static (Color Background, Color Ink) SampleColors(SKBitmap bitmap, Rect box)
    {
        var samples = new List<SKColor>();
        int step = Math.Max(1, (int)box.Width / 80);
        for (int y = (int)box.Top; y < box.Bottom; y += Math.Max(1, (int)box.Height / 20))
            for (int x = (int)box.Left; x < box.Right; x += step)
                samples.Add(bitmap.GetPixel(x, y));

        static int Brightness(SKColor c) => 3 * c.Red + 6 * c.Green + c.Blue;
        samples.Sort((a, b) => Brightness(a).CompareTo(Brightness(b)));
        var background = samples[samples.Count / 2];
        bool light = Brightness(background) > 1400;
        var ink = samples[light ? samples.Count / 40 : samples.Count - 1 - samples.Count / 40];
        return (Color.FromRgb(background.Red, background.Green, background.Blue),
            Math.Abs(Brightness(ink) - Brightness(background)) > 650
                ? Color.FromRgb(ink.Red, ink.Green, ink.Blue) : light ? Colors.Black : Colors.White);
    }
}
