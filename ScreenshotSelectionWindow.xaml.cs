using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Drawing = System.Drawing;

namespace Shiyi;

public partial class ScreenshotSelectionWindow : Window
{
    private readonly Drawing.Rectangle _bounds;
    private readonly BitmapSource _frame;
    private Point? _start;

    internal BitmapSource? Result { get; private set; }
    internal Native.Point Anchor { get; private set; }
    internal Native.Point Origin { get; private set; }

    internal ScreenshotSelectionWindow(BitmapSource frame, Drawing.Rectangle bounds)
    {
        InitializeComponent();
        _frame = frame;
        _bounds = bounds;
        ScreenImage.Source = frame;
        SourceInitialized += (_, _) =>
            Native.SetWindowPos(new WindowInteropHelper(this).Handle, -1, bounds.X, bounds.Y, bounds.Width, bounds.Height, 0x0010);
        Surface.SizeChanged += (_, _) => DrawSelection(Rect.Empty);
    }

    internal static BitmapSource Capture(Drawing.Rectangle bounds)
    {
        const Drawing.Imaging.PixelFormat format = Drawing.Imaging.PixelFormat.Format32bppRgb;
        using var bitmap = new Drawing.Bitmap(bounds.Width, bounds.Height, format);
        using (var graphics = Drawing.Graphics.FromImage(bitmap))
            graphics.CopyFromScreen(bounds.Location, Drawing.Point.Empty, bounds.Size);

        var data = bitmap.LockBits(new Drawing.Rectangle(Drawing.Point.Empty, bounds.Size),
            Drawing.Imaging.ImageLockMode.ReadOnly, format);
        try
        {
            var image = BitmapSource.Create(bounds.Width, bounds.Height, 96, 96, PixelFormats.Bgr32, null,
                data.Scan0, data.Stride * bounds.Height, data.Stride);
            image.Freeze();
            return image;
        }
        finally { bitmap.UnlockBits(data); }
    }

    private void StartSelection(object sender, MouseButtonEventArgs e)
    {
        _start = Position(e);
        Surface.CaptureMouse();
        Hint.Visibility = Visibility.Collapsed;
        e.Handled = true;
    }

    private void MoveSelection(object sender, MouseEventArgs e)
    {
        if (_start is { } start)
            DrawSelection(new Rect(start, Position(e)));
    }

    private void FinishSelection(object sender, MouseButtonEventArgs e)
    {
        if (_start is not { } start)
            return;

        var end = Position(e);
        _start = null;
        Surface.ReleaseMouseCapture();
        e.Handled = true;
        var pixels = ToPixels(new Rect(start, end), Surface.RenderSize, _frame.PixelWidth, _frame.PixelHeight);
        if (pixels.Width < 6 || pixels.Height < 6)
        {
            DrawSelection(Rect.Empty);
            Hint.Visibility = Visibility.Visible;
            return;
        }

        var crop = new WriteableBitmap(new CroppedBitmap(_frame, pixels));
        crop.Freeze();
        Result = crop;
        Origin = new Native.Point(_bounds.X + pixels.X, _bounds.Y + pixels.Y);
        Anchor = new Native.Point(_bounds.X + (int)(end.X * _bounds.Width / Surface.ActualWidth),
            _bounds.Y + (int)(end.Y * _bounds.Height / Surface.ActualHeight));
        DialogResult = true;
    }

    internal static Int32Rect ToPixels(Rect selection, Size size, int width, int height)
    {
        int left = Math.Clamp((int)Math.Floor(selection.Left * width / size.Width), 0, width);
        int top = Math.Clamp((int)Math.Floor(selection.Top * height / size.Height), 0, height);
        int right = Math.Clamp((int)Math.Ceiling(selection.Right * width / size.Width), left, width);
        int bottom = Math.Clamp((int)Math.Ceiling(selection.Bottom * height / size.Height), top, height);
        return new Int32Rect(left, top, right - left, bottom - top);
    }

    private Point Position(MouseEventArgs e)
    {
        var point = e.GetPosition(Surface);
        return new Point(Math.Clamp(point.X, 0, Surface.ActualWidth), Math.Clamp(point.Y, 0, Surface.ActualHeight));
    }

    private void DrawSelection(Rect selection)
    {
        var screen = new RectangleGeometry(new Rect(Surface.RenderSize));
        Shade.Data = selection.IsEmpty
            ? screen
            : new CombinedGeometry(GeometryCombineMode.Exclude, screen, new RectangleGeometry(selection));
        Outline.Visibility = selection.IsEmpty ? Visibility.Collapsed : Visibility.Visible;
        if (!selection.IsEmpty)
        {
            Outline.Width = selection.Width;
            Outline.Height = selection.Height;
            Canvas.SetLeft(Outline, selection.X);
            Canvas.SetTop(Outline, selection.Y);
        }
    }

    private void CancelOnEscape(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            DialogResult = false;
            e.Handled = true;
        }
    }

    private void CancelSelection(object sender, MouseButtonEventArgs e)
    {
        DialogResult = false;
        e.Handled = true;
    }
}
