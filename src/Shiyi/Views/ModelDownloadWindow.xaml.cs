using System;
using System.ComponentModel;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace Shiyi;

public partial class ModelDownloadWindow : Window
{
    private CancellationTokenSource? _download;
    private bool _closeAfterCancel;
    private bool _closed;
    private bool _ready;

    internal event Action? Downloaded;
    internal bool IsReady => _ready;

    public ModelDownloadWindow()
    {
        InitializeComponent();
        if (TranslationModel.FindInstalled() is not null)
            ShowReady();
    }

    private async void StartDownloadOnLoad(object sender, RoutedEventArgs e)
    {
        Loaded -= StartDownloadOnLoad;
        if (!_ready)
            await DownloadAsync();
    }

    private async void HandleAction(object sender, RoutedEventArgs e)
    {
        if (_ready || _download is not null)
            Close();
        else
            await DownloadAsync();
    }

    private async Task DownloadAsync()
    {
        using var source = new CancellationTokenSource();
        _download = source;
        ActionButton.Content = Ui.T("ExitApp");
        StatusText.Text = Ui.T("Downloading");
        ProgressPanel.Visibility = Visibility.Visible;
        SetProgress(0);
        var progress = new Progress<long>(downloaded =>
        {
            if (_download == source && !source.IsCancellationRequested)
                SetProgress(downloaded);
        });

        try
        {
            await Task.Run(() => TranslationModel.DownloadAsync(progress, source.Token), source.Token);
            SetProgress(TranslationModel.FileSize);
            ShowReady();
            if (!_closed)
                Downloaded?.Invoke();
        }
        catch (OperationCanceledException) when (source.IsCancellationRequested)
        {
            StatusText.Text = Ui.T("DownloadCancelled");
        }
        catch (OperationCanceledException)
        {
            StatusText.Text = Ui.T("Timeout");
        }
        catch (InvalidDataException)
        {
            StatusText.Text = Ui.T("InvalidModel");
        }
        catch (UnauthorizedAccessException)
        {
            StatusText.Text = Ui.T("SaveFailed");
        }
        catch (Exception error) when (error is HttpRequestException or IOException)
        {
            StatusText.Text = Ui.T("DownloadFailed");
        }
        finally
        {
            _download = null;
            if (!_ready && !_closed)
            {
                ProgressPanel.Visibility = Visibility.Collapsed;
                ActionButton.Content = Ui.T("Retry");
                ActionButton.IsEnabled = true;
            }
            if (_closeAfterCancel && !_closed)
                Close();
        }
    }

    private void SetProgress(long downloaded)
    {
        int percentage = (int)(downloaded * 100 / TranslationModel.FileSize);
        DownloadProgress.Value = percentage;
        ProgressText.Text = $"{percentage}%  ·  {downloaded / 1_000_000:N0} / {TranslationModel.FileSize / 1_000_000:N0} MB";
    }

    private void ShowReady()
    {
        _ready = true;
        StatusText.Text = Ui.T("ModelReady");
        ActionButton.Content = Ui.T("Close");
        ActionButton.IsEnabled = true;
    }

    private void CancelDownload()
    {
        ActionButton.IsEnabled = false;
        StatusText.Text = Ui.T("Cancelling");
        _download?.Cancel();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (_download is not null)
        {
            _closeAfterCancel = true;
            e.Cancel = true;
            CancelDownload();
        }
        base.OnClosing(e);
    }

    protected override void OnClosed(EventArgs e)
    {
        _closed = true;
        _download?.Cancel();
        base.OnClosed(e);
    }
}
