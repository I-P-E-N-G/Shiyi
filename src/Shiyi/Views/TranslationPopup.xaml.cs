using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

namespace Shiyi;

public partial class TranslationPopup : Window
{
    internal static readonly string[] Languages = ["简体中文", "繁體中文", "英语", "日语", "韩语", "法语", "德语", "西班牙语"];
    private static readonly Brush BodyBrush = (Brush)new BrushConverter().ConvertFromString("#1E293A")!;
    private static readonly Brush StatusBrush = (Brush)new BrushConverter().ConvertFromString("#59677B")!;
    private readonly nint _handle;
    private Native.Point _anchor;
    private bool _hasText, _hasAnchor;
    private int _preferredWidth = 386;

    internal nint Handle => _handle;
    internal string? TranslatedText => _hasText ? BodyText.Text : null;
    internal ScreenshotOverlay? Screenshot { get; private set; }
    internal event Action<string>? LanguageChanged;
    internal event Action? Dismissed;

    public TranslationPopup()
    {
        InitializeComponent();
        _handle = new WindowInteropHelper(this).EnsureHandle();
        foreach (string language in Languages)
        {
            var item = new MenuItem { Tag = language, IsCheckable = true };
            item.Click += (_, _) =>
            {
                item.IsChecked = true;
                LanguageChanged?.Invoke(language);
            };
            LanguageMenu.Items.Add(item);
        }
        SizeChanged += (_, _) => MoveToAnchor();
        Closing += (_, e) =>
        {
            e.Cancel = true;
            Dismissed?.Invoke();
        };
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                Dismissed?.Invoke();
                e.Handled = true;
            }
        };
    }

    internal void SetAppearance(int fontSize, int width)
    {
        BodyText.FontSize = fontSize;
        Definitions.FontSize = fontSize - 1;
        TextBlock.SetLineHeight(Definitions, fontSize + 7);
        _preferredWidth = width;
        if (Screenshot is null || BodyText.IsVisible)
            Width = width;
    }

    internal void SetLanguage(string language)
    {
        LanguageText.Text = Ui.LanguageName(language);
        foreach (MenuItem item in LanguageMenu.Items)
        {
            item.Header = Ui.LanguageName((string)item.Tag);
            item.IsChecked = Equals(item.Tag, language);
        }
    }

    internal void PrepareLayout()
    {
        if (_hasAnchor)
            return;

        Opacity = 0;
        Native.SetWindowPos(_handle, 0, -30000, -30000, 0, 0, 0x0015);
        Show();
        UpdateLayout();
        Hide();
        Opacity = 1;
    }

    internal void Present(Native.Point point)
    {
        _anchor = point;
        _hasAnchor = true;
        if (!IsVisible)
        {
            Opacity = 0;
            Show();
            MoveToAnchor();
            Opacity = 1;
        }
        else
            MoveToAnchor();
    }

    internal void ShowStatus(string status)
    {
        if (!_hasText && BodyText.Visibility == Visibility.Visible && BodyText.Text == status && !CopyButton.IsEnabled)
            return;

        Width = _preferredWidth;
        ScreenshotActions.Visibility = Visibility.Collapsed;
        Divider.Visibility = Visibility.Visible;
        WordCard.Visibility = Visibility.Collapsed;
        BodyText.Visibility = Visibility.Visible;
        _hasText = false;
        CopyButton.IsEnabled = false;
        CopyButton.ToolTip = Ui.T("Copy");
        BodyText.Foreground = StatusBrush;
        BodyText.Text = status;
        BodyText.ScrollToHome();
    }

    internal void AttachScreenshot(ScreenshotOverlay overlay)
    {
        Screenshot = overlay;
        overlay.Closed += (_, _) =>
        {
            if (Screenshot == overlay)
            {
                Screenshot = null;
                Dismissed?.Invoke();
            }
        };
        overlay.Show();
        MoveToAnchor();
    }

    internal void ShowScreenshotResult(string[] translations)
    {
        _hasText = true;
        Screenshot!.SetTranslations(translations);
        BodyText.Text = string.Join(Environment.NewLine, translations);
        BodyText.Foreground = BodyBrush;
        BodyText.ScrollToHome();
        OriginalButton.Content = Ui.T("OriginalImage");
        ScreenshotActions.Visibility = Visibility.Visible;
        CopyButton.IsEnabled = true;
        SetTextVisible(false);
    }

    private void ToggleOriginal(object sender, RoutedEventArgs e)
    {
        OriginalButton.Content = Screenshot?.ToggleOriginal() == true ? Ui.T("TranslatedImage") : Ui.T("OriginalImage");
    }

    private void ToggleText(object sender, RoutedEventArgs e) => SetTextVisible(!BodyText.IsVisible);

    private void SetTextVisible(bool visible)
    {
        Divider.Visibility = BodyText.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        TextButton.Content = visible ? Ui.T("Hide") : Ui.T("Text");
        Width = visible ? _preferredWidth : Ui.Code.StartsWith("zh", StringComparison.Ordinal) ? 304 : 420;
    }

    internal void ShowDictionary(DictionaryEntry entry)
    {
        _hasText = true;
        Headword.Text = entry.Word;
        Phonetic.Text = entry.Phonetic.Length == 0 ? "" : $"  [{entry.Phonetic}]";
        Definitions.ItemsSource = entry.Meanings.Select(line =>
        {
            var part = Regex.Match(line, @"^(?:[a-z]{1,7}\.|\[[^\]]{1,5}\])(?=\s|[\u4e00-\u9fff])");
            return new { Part = part.Value, Meaning = line[part.Length..].TrimStart() };
        }).ToArray();
        BodyText.Visibility = Visibility.Collapsed;
        BodyText.Text = entry.Word + Phonetic.Text + Environment.NewLine + string.Join(Environment.NewLine, entry.Meanings);
        WordCard.Visibility = Visibility.Visible;
        MeaningsScroll.ScrollToHome();
        CopyButton.ToolTip = Ui.T("CopyWord");
        CopyButton.IsEnabled = true;
    }

    internal void Append(string text)
    {
        if (!_hasText)
        {
            if (string.IsNullOrWhiteSpace(text))
                return;

            BodyText.Foreground = BodyBrush;
            BodyText.Text = text.TrimStart();
            _hasText = true;
            return;
        }

        BodyText.AppendText(text);
    }

    internal void Finish() => CopyButton.IsEnabled = _hasText;

    internal void Scroll(int delta)
    {
        if (!IsVisible)
            return;

        int lines = System.Windows.Forms.SystemInformation.MouseWheelScrollLines;
        if (WordCard.IsVisible)
        {
            double step = lines < 0 ? MeaningsScroll.ViewportHeight : lines * 23;
            MeaningsScroll.ScrollToVerticalOffset(MeaningsScroll.VerticalOffset - delta / 120.0 * step);
            return;
        }
        double distance = lines < 0 ? BodyText.ViewportHeight : lines * BodyText.FontSize * 1.4;
        BodyText.ScrollToVerticalOffset(BodyText.VerticalOffset - delta / 120.0 * distance);
    }

    internal void Conceal()
    {
        LanguageMenu.IsOpen = false;
        if (IsVisible)
            Hide();
        var overlay = Screenshot;
        Screenshot = null;
        overlay?.Close();
        Width = _preferredWidth;
    }

    private void OpenLanguages(object sender, RoutedEventArgs e)
    {
        LanguageMenu.PlacementTarget = LanguageButton;
        LanguageMenu.IsOpen = true;
    }

    private void CopyTranslation(object sender, RoutedEventArgs e)
    {
        try
        {
            Clipboard.SetText(BodyText.Text.TrimEnd());
            CopyButton.ToolTip = Ui.T("Copied");
        }
        catch (ExternalException) { CopyButton.ToolTip = Ui.T("ClipboardBusy"); }
    }

    private void Dismiss(object sender, RoutedEventArgs e) => Dismissed?.Invoke();

    private void MoveToAnchor()
    {
        if (!IsVisible || !_hasAnchor)
            return;

        var monitor = Native.MonitorFromPoint(_anchor, 2);
        var info = new Native.MonitorInfo { Size = (uint)Marshal.SizeOf<Native.MonitorInfo>() };
        if (!Native.GetMonitorInfoW(monitor, ref info))
            return;

        double scale = Native.GetDpiForMonitor(monitor, 0, out uint dpi, out _) == 0 ? dpi / 96.0 : 1;
        int width = (int)Math.Ceiling(ActualWidth * scale);
        int height = (int)Math.Ceiling(ActualHeight * scale);
        int gap = (int)Math.Round(4 * scale);
        var area = info.Work;
        int x = _anchor.X + gap;
        int y = _anchor.Y + gap;
        if (x + width > area.Right)
            x = _anchor.X - width - gap;
        if (y + height > area.Bottom)
            y = _anchor.Y - height - gap;

        if (Screenshot is { } screenshot)
        {
            x = screenshot.Origin.X + screenshot.PixelWidth - width;
            y = screenshot.Origin.Y + screenshot.PixelHeight;
            if (y + height > area.Bottom && screenshot.Origin.Y - height >= area.Top)
                y = screenshot.Origin.Y - height;
        }

        x = Math.Clamp(x, area.Left, Math.Max(area.Left, area.Right - width));
        y = Math.Clamp(y, area.Top, Math.Max(area.Top, area.Bottom - height));
        Native.SetWindowPos(_handle, -1, x, y, 0, 0, 0x0011); // top of the topmost band, without activation or resizing
    }
}
