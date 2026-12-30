using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace Shiyi;

internal static class ClipboardCapture
{
    private const uint Bitmap = 2;
    private const uint UnicodeText = 13;
    private const int MaximumTextBytes = 1024 * 1024;
    private const int MaximumBackupBytes = 64 * 1024 * 1024;
    private static readonly uint DataObject = RegisterClipboardFormatW("DataObject");
    private static readonly uint OlePrivateData = RegisterClipboardFormatW("Ole Private Data");
    private static readonly uint VirtualFileContents = RegisterClipboardFormatW("FileContents");
    private static readonly SemaphoreSlim Transaction = new(1, 1);

    internal static async Task<string?> ReadAsync(MouseGesture.Gesture gesture, nint focus,
        nint clipboardWindow, CancellationToken cancellation)
    {
        if (!gesture.IsPending || cancellation.IsCancellationRequested || !Transaction.Wait(0))
            return null;

        try { return await CaptureAsync(gesture, focus, clipboardWindow, cancellation); }
        finally { Transaction.Release(); }
    }

    private static async Task<string?> CaptureAsync(MouseGesture.Gesture gesture, nint focus,
        nint clipboardWindow, CancellationToken cancellation)
    {
        nint sourceWindow = gesture.Window;
        uint sourceProcess = Native.ProcessOf(sourceWindow);
        uint focusProcess = Native.ProcessOf(focus);
        if (sourceProcess == 0 || focusProcess == 0 || Native.FocusedControl(sourceWindow) != focus)
            return null;

        // Clipboard monitors may briefly hold the lock. Never retry across an intervening copy.
        uint before = Native.GetClipboardSequenceNumber();
        for (int attempt = 0; !OpenClipboard(clipboardWindow); attempt++)
        {
            if (attempt >= 3)
                return null;
            await Task.Delay(10, cancellation);
            if (!gesture.IsPending || Native.GetClipboardSequenceNumber() != before)
                return null;
        }

        uint original;
        List<(uint Format, nint Handle)>? saved;
        try
        {
            if (!gesture.IsPending || Native.GetClipboardSequenceNumber() != before)
                return null;
            saved = Snapshot(cancellation, out original);
        }
        finally { CloseClipboard(); }
        if (saved is null)
            return null;

        try
        {
            if (!gesture.IsPending || cancellation.IsCancellationRequested || Native.GetForegroundWindow() != sourceWindow ||
                Native.GetClipboardSequenceNumber() != original || !Native.Copy(sourceWindow, focus))
                return null;

            // Restore the clipboard even if the translation was canceled while the target was copying.
            var started = Stopwatch.StartNew();
            while (started.ElapsedMilliseconds < 450)
            {
                if (Native.GetClipboardSequenceNumber() != original && OpenClipboard(clipboardWindow))
                {
                    try
                    {
                        uint owner = Native.ProcessOf(Native.GetClipboardOwner());
                        if (owner != sourceProcess && owner != focusProcess)
                            return null;

                        try { return !gesture.IsPending || cancellation.IsCancellationRequested ? null : ReadText(); }
                        finally { Restore(saved); }
                    }
                    finally { CloseClipboard(); }
                }

                await Task.Delay(started.ElapsedMilliseconds < 40 ? 5 : 15);
            }

            return null;
        }
        finally { FreeBackup(saved); }
    }

    private static List<(uint Format, nint Handle)>? Snapshot(CancellationToken cancellation, out uint sequence)
    {
        sequence = 0;
        var saved = new List<(uint, nint)>();
        bool complete = false, ole = false;
        long remaining = MaximumBackupBytes;
        try
        {
            for (uint format = EnumClipboardFormats(0); format != 0; format = EnumClipboardFormats(format))
            {
                if (cancellation.IsCancellationRequested)
                    return null;

                // OLE owner metadata cannot be transferred to a different clipboard owner.
                if (format == DataObject || format == OlePrivateData)
                {
                    ole = true;
                    continue;
                }

                if (format == VirtualFileContents || (format < 0xC000 && format is not (1 or Bitmap or 7 or 8 or UnicodeText or 15 or 16 or 17)))
                    return null;

                nint data = GetClipboardData(format);
                long size = BackupSize(format, data);
                if (size <= 0 || size > remaining)
                    return null;

                nint copy = OleDuplicateData(data, (ushort)format, 0);
                if (copy == 0)
                    return null;

                saved.Add((format, copy));
                remaining -= size;
            }

            // A failed enumeration must not be mistaken for an empty or fully backed-up clipboard.
            if (Marshal.GetLastPInvokeError() != 0 || (ole && saved.Count == 0))
                return null;

            sequence = Native.GetClipboardSequenceNumber();
            complete = true;
            return saved;
        }
        finally
        {
            if (!complete)
                FreeBackup(saved);
        }
    }

    private static long BackupSize(uint format, nint data)
    {
        if (data == 0)
            return 0;
        if (format == Bitmap)
            return GetObjectW(data, Marshal.SizeOf<BitmapInfo>(), out var bitmap) == 0 ? 0 :
                (long)bitmap.RowBytes * Math.Abs((long)bitmap.Height) * bitmap.Planes;
        return (long)GlobalSize(data);
    }

    private static string? ReadText()
    {
        nint handle = GetClipboardData(UnicodeText);
        if (handle == 0)
            return null;

        nuint size = GlobalSize(handle);
        if (size < 2 || size > MaximumTextBytes)
            return null;

        nint allocated = GlobalLock(handle);
        if (allocated == 0)
            return null;

        try
        {
            string text = Marshal.PtrToStringUni(allocated, (int)(size / 2));
            int end = text.IndexOf('\0');
            return end < 0 ? text : text[..end];
        }
        finally { GlobalUnlock(handle); }
    }

    private static void Restore(List<(uint Format, nint Handle)> saved)
    {
        if (!EmptyClipboard())
            return;

        for (int index = 0; index < saved.Count; index++)
        {
            var (format, handle) = saved[index];
            if (SetClipboardData(format, handle) != 0)
                saved[index] = (format, 0);
        }
    }

    private static void FreeBackup(List<(uint Format, nint Handle)> saved)
    {
        foreach (var (format, handle) in saved)
        {
            if (handle == 0)
                continue;
            if (format == Bitmap)
                DeleteObject(handle);
            else
                GlobalFree(handle);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapInfo { public int Type, Width, Height, RowBytes; public ushort Planes, BitsPerPixel; public nint Bits; }

    [DllImport("user32")] private static extern bool OpenClipboard(nint window);
    [DllImport("user32")] private static extern bool CloseClipboard();
    [DllImport("user32")] private static extern bool EmptyClipboard();
    [DllImport("user32", SetLastError = true)] private static extern uint EnumClipboardFormats(uint format);
    [DllImport("user32", CharSet = CharSet.Unicode, ExactSpelling = true)] private static extern uint RegisterClipboardFormatW(string format);
    [DllImport("user32")] private static extern nint GetClipboardData(uint format);
    [DllImport("user32")] private static extern nint SetClipboardData(uint format, nint handle);
    [DllImport("kernel32")] private static extern nuint GlobalSize(nint handle);
    [DllImport("kernel32")] private static extern nint GlobalLock(nint handle);
    [DllImport("kernel32")] private static extern bool GlobalUnlock(nint handle);
    [DllImport("kernel32")] private static extern nint GlobalFree(nint handle);
    [DllImport("ole32")] private static extern nint OleDuplicateData(nint data, ushort format, uint flags);
    [DllImport("gdi32", ExactSpelling = true)] private static extern int GetObjectW(nint handle, int size, out BitmapInfo info);
    [DllImport("gdi32")] private static extern bool DeleteObject(nint handle);
}
