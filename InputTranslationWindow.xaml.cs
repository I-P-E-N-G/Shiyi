using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;

namespace Shiyi;

public partial class InputTranslationWindow : Window
{
    internal event Action<string, string?, string>? TranslateRequested;
    internal event Action? InputChanged;

    internal InputTranslationWindow(string target, int fontSize)
    {
        InitializeComponent();
        MaxWidth = SystemParameters.WorkArea.Width;
        MaxHeight = SystemParameters.WorkArea.Height;
        SourceText.FontSize = ResultText.FontSize = fontSize;
        SourceBox.Items.Add(Ui.Option("Detect", ""));
        Ui.AddLanguages(SourceBox);
        Ui.AddLanguages(TargetBox);
        SourceBox.SelectedIndex = 0;
        TargetBox.SelectedValue = target;
        SourceText.TextChanged += (_, _) => ResetResult();
        SourceBox.SelectionChanged += (_, _) => ResetResult();
        TargetBox.SelectionChanged += (_, _) => ResetResult();
    }

    internal void FocusInput()
    {
        if (WindowState == WindowState.Minimized)
            WindowState = WindowState.Normal;
        Activate();
        SourceText.Focus();
    }

    private void ResetResult()
    {
        InputChanged?.Invoke();
        SourceHint.Visibility = SourceText.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        BeginTranslation("");
        TranslateButton.IsEnabled = !string.IsNullOrWhiteSpace(SourceText.Text);
    }

    internal void BeginTranslation(string status)
    {
        ResultText.Clear();
        ResultHint.Visibility = Visibility.Visible;
        Status.Text = status;
        TranslateButton.IsEnabled = CopyButton.IsEnabled = false;
    }

    internal void Append(string piece)
    {
        ResultHint.Visibility = Visibility.Collapsed;
        ResultText.AppendText(piece);
    }

    internal void FinishTranslation(string? error = null)
    {
        TranslateButton.IsEnabled = true;
        CopyButton.IsEnabled = error is null && ResultText.Text.Length > 0;
        Status.Text = error ?? (CopyButton.IsEnabled ? "" : Ui.T("NoResult"));
    }

    private void Translate(object sender, RoutedEventArgs e)
    {
        if (TranslateButton.IsEnabled)
            TranslateRequested?.Invoke(SourceText.Text.Trim(), SourceBox.SelectedIndex == 0 ? null : (string)SourceBox.SelectedValue,
                (string)TargetBox.SelectedValue);
    }

    private void HandleKey(object sender, KeyEventArgs e)
    {
        if (SourceBox.IsDropDownOpen || TargetBox.IsDropDownOpen)
            return;
        if (e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.Control)
            Translate(sender, e);
        else if (e.Key == Key.Escape)
            Close();
        else
            return;
        e.Handled = true;
    }

    private void SwapLanguages(object sender, RoutedEventArgs e)
    {
        var source = (string)SourceBox.SelectedValue;
        var target = (string)TargetBox.SelectedValue;
        var original = SourceText.Text;
        var translation = CopyButton.IsEnabled ? ResultText.Text : "";
        bool automatic = SourceBox.SelectedIndex == 0;
        if (automatic)
        {
            // The engine does not return a detected language. Keep the reverse direction editable.
            source = target is "简体中文" or "繁體中文" ? "英语" : "简体中文";
            foreach (char c in original)
            {
                if (c is >= 'ぁ' and <= 'ヿ') { source = "日语"; break; }
                if (c is >= '가' and <= '힣') { source = "韩语"; break; }
                if (c is >= '一' and <= '鿿') source = "简体中文";
            }
        }
        SourceBox.SelectedValue = target;
        TargetBox.SelectedValue = source;
        if (translation.Length > 0)
        {
            SourceText.Text = translation;
            Append(original);
            FinishTranslation();
        }
        if (automatic && original.Length > 0)
            Status.Text = Ui.T("Swapped");
        FocusInput();
    }

    private void ClearSource(object sender, RoutedEventArgs e)
    {
        SourceText.Clear();
        FocusInput();
    }

    private void CopyResult(object sender, RoutedEventArgs e)
    {
        try
        {
            Clipboard.SetText(ResultText.Text);
            Status.Text = Ui.T("Copied");
        }
        catch (ExternalException) { Status.Text = Ui.T("ClipboardBusy"); }
    }

    private void DragWindow(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
            DragMove();
    }

    private void MinimizeWindow(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void CloseWindow(object sender, RoutedEventArgs e) => Close();
}
