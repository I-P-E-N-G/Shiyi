using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Shiyi;

internal sealed class ScreenshotOverlay : Window
{
    private readonly Image _image = new() { Stretch = Stretch.Fill };
    private readonly BitmapSource _original;
    private ImageSource? _translation;
    internal ScreenshotBlock[] Blocks { get; }
    internal Native.Point Origin { get; }
    internal int PixelWidth => _original.PixelWidth;
    internal int PixelHeight => _original.PixelHeight;

    internal ScreenshotOverlay(BitmapSource original, Native.Point origin, ScreenshotBlock[] blocks)
    {
        _original = original;
        Origin = origin;
        Blocks = blocks;
        Title = Ui.T("AppName") + " · " + Ui.T("Screenshot");
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        Topmost = true;
        _image.Source = original;
        Content = _image;
        SourceInitialized += (_, _) => Native.SetWindowPos(new WindowInteropHelper(this).Handle, -1,
            origin.X, origin.Y, original.PixelWidth, original.PixelHeight, 0x0010);
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
                Close();
        };
        MouseRightButtonDown += (_, _) => Close();
    }

    internal void SetTranslations(string[] translations)
    {
        var drawing = new DrawingGroup();
        using (var dc = drawing.Open())
        {
            dc.DrawImage(_original, new Rect(0, 0, _original.PixelWidth, _original.PixelHeight));
            for (int i = 0; i < Blocks.Length; i++)
            {
                var block = Blocks[i];
                string text = translations[i].Trim();
                if (text == block.Text || text.Length == 0)
                    continue;
                DrawTranslation(dc, block, text);
            }
        }
        drawing.Freeze();
        _image.Source = _translation = new DrawingImage(drawing);
    }

    internal bool ToggleOriginal()
    {
        bool original = _image.Source != _original;
        _image.Source = original ? _original : _translation;
        return original;
    }

    private static void DrawTranslation(DrawingContext dc, ScreenshotBlock block, string text)
    {
        var box = block.Bounds;
        double inset = Math.Min(4, box.Width * .05);
        double size = block.LineHeight * .72;
        var formatted = new FormattedText(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
            new Typeface(SystemFonts.MessageFontFamily, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal),
            size, new SolidColorBrush(block.Ink), 1)
        {
            MaxTextWidth = box.Width - 2 * inset,
            LineHeight = size * 1.25,
            Trimming = TextTrimming.None
        };
        double minimum = Math.Min(size, Math.Max(10, size * .65));
        while (formatted.Height > box.Height && size > minimum)
        {
            size = Math.Max(minimum, size * .93);
            formatted.SetFontSize(size);
            formatted.LineHeight = size * 1.25;
        }
        if (formatted.Height > box.Height)
        {
            formatted.MaxTextHeight = box.Height;
            formatted.Trimming = TextTrimming.CharacterEllipsis;
        }
        dc.PushClip(new RectangleGeometry(box));
        dc.DrawRectangle(new SolidColorBrush(block.Background), null, box);
        dc.DrawText(formatted, new Point(box.Left + inset, box.Top + (box.Height - formatted.Height) / 2));
        dc.Pop();
    }
}
