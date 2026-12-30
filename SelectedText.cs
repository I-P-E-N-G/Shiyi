using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Automation;

namespace Shiyi;

internal sealed class SelectedText
{
    private enum Source { Unsupported, Empty, Protected, Selection }
    private readonly HashSet<nint> _reading = [];

    private static CacheRequest SelectionCache()
    {
        // Fetch the control's metadata and text pattern in the same cross-process call.
        var request = new CacheRequest { TreeFilter = Automation.RawViewCondition };
        request.Add(AutomationElement.ProcessIdProperty);
        request.Add(AutomationElement.IsPasswordProperty);
        request.Add(AutomationElement.NativeWindowHandleProperty);
        request.Add(TextPattern.Pattern);
        return request;
    }

    private static bool IsProviderError(Exception error) => error is COMException or InvalidOperationException or
        ElementNotAvailableException or ElementNotEnabledException or UnauthorizedAccessException or
        NotSupportedException or ArgumentException or TimeoutException;

    internal static Task PrepareAsync(nint appWindow) => Task.Run(() =>
    {
        try
        {
            using var active = SelectionCache().Activate();
            _ = AutomationElement.FromHandle(appWindow);
        }
        catch (Exception error) when (IsProviderError(error)) { }
    });

    internal async Task<string?> ReadAsync(MouseGesture.Gesture gesture, nint clipboardWindow, CancellationToken cancellation)
    {
        nint sourceWindow = gesture.Window;
        if (!gesture.IsPending || cancellation.IsCancellationRequested || Native.GetForegroundWindow() != sourceWindow)
            return null;

        // A hung automation provider should not disable selection in every other window.
        lock (_reading)
        {
            if (_reading.Count >= 2 || !_reading.Add(sourceWindow))
                return null;
        }

        nint focus = Native.FocusedControl(sourceWindow);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        timeout.CancelAfter(500);
        var token = timeout.Token;
        var read = Task.Run(() =>
        {
            try { return ReadSelection(gesture, focus, token); }
            finally { lock (_reading) _reading.Remove(sourceWindow); }
        });

        try
        {
            var result = await read.WaitAsync(token).ConfigureAwait(false);
            if (!StillFocused())
                return null;
            if (result.Source == Source.Unsupported && focus != 0)
            {
                timeout.CancelAfter(500);
                var capture = Task.Run(() => ClipboardCapture.ReadAsync(gesture, focus, clipboardWindow, token), token);
                string? text = await capture.WaitAsync(token).ConfigureAwait(false);
                return StillFocused() ? text?.Trim() : null;
            }

            return result.Text?.Trim();
        }
        catch (OperationCanceledException) when (!cancellation.IsCancellationRequested) { return null; }

        bool StillFocused() => gesture.IsPending && !token.IsCancellationRequested &&
            Native.GetForegroundWindow() == sourceWindow && Native.FocusedControl(sourceWindow) == focus;
    }

    private static (Source Source, string? Text) ReadSelection(MouseGesture.Gesture gesture, nint focus, CancellationToken token)
    {
        try
        {
            nint sourceWindow = gesture.Window;
            if (!gesture.IsPending || token.IsCancellationRequested || Native.GetForegroundWindow() != sourceWindow)
                return (Source.Empty, null);

            uint sourceProcess = Native.ProcessOf(sourceWindow);
            uint focusProcess = focus == 0 || focus == sourceWindow ? sourceProcess : Native.ProcessOf(focus);
            var request = SelectionCache();
            using var active = request.Activate();
            var element = AutomationElement.FocusedElement;
            if (element is null || sourceProcess == 0)
                return (Source.Protected, null);

            for (int level = 0; element is not null && level < 8; level++)
            {
                if (!gesture.IsPending || token.IsCancellationRequested)
                    return (Source.Empty, null);

                // A hosted control can belong to a different process from its top-level window.
                var info = element.Cached;
                if (info.ProcessId <= 0 || (info.ProcessId != sourceProcess && info.ProcessId != focusProcess))
                    return (level == 0 ? Source.Protected : Source.Unsupported, null);
                if (info.IsPassword)
                    return (Source.Protected, null);

                if (element.TryGetCachedPattern(TextPattern.Pattern, out var pattern) &&
                    pattern is TextPattern textPattern && textPattern.SupportedTextSelection != SupportedTextSelection.None)
                {
                    var ranges = textPattern.GetSelection();
                    if (ranges.Length == 1)
                        return (Source.Selection, ranges[0].GetText(-1));

                    var selected = new StringBuilder();
                    foreach (var range in ranges)
                    {
                        if (!gesture.IsPending || token.IsCancellationRequested)
                            return (Source.Empty, null);

                        var text = range.GetText(-1);
                        if (string.IsNullOrWhiteSpace(text))
                            continue;

                        if (selected.Length != 0)
                            selected.Append('\n');
                        selected.Append(text);
                    }

                    if (selected.Length != 0)
                        return (Source.Selection, selected.ToString());
                    return (Source.Empty, null);
                }

                if (info.NativeWindowHandle == unchecked((int)sourceWindow))
                    break;

                element = TreeWalker.RawViewWalker.GetParent(element, request);
            }

            return (Source.Unsupported, null);
        }
        catch (Exception error) when (IsProviderError(error))
        {
            return (Source.Protected, null);
        }
    }
}
