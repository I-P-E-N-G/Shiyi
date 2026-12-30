using System;
using System.Runtime.InteropServices;
using System.Text;

namespace Shiyi;

internal static class Native
{
    [StructLayout(LayoutKind.Sequential)]
    internal readonly record struct Point(int X, int Y);

    [StructLayout(LayoutKind.Sequential)]
    internal struct MouseHookData { public Point Point; public uint MouseData, Flags, Time; public nuint ExtraInfo; }

    [StructLayout(LayoutKind.Sequential)]
    internal struct Rect { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    internal struct MonitorInfo { public uint Size; public Rect Monitor, Work; public uint Flags; }

    [StructLayout(LayoutKind.Sequential)]
    private struct GuiThreadInfo
    {
        public uint Size, Flags;
        public nint Active, Focus, Capture, MenuOwner, MoveSize, Caret;
        public Rect CaretRect;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct Message
    {
        public nint Window;
        public uint Id;
        public nuint WParam;
        public nint LParam;
        public uint Time;
        public Point Point;
        public uint Private;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MouseInput { public int X, Y; public uint Data, Flags, Time; public nuint ExtraInfo; }

    [StructLayout(LayoutKind.Sequential)]
    private struct KeyInput { public ushort Key, Scan; public uint Flags, Time; public nuint ExtraInfo; }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputData
    {
        [FieldOffset(0)] public MouseInput Mouse;
        [FieldOffset(0)] public KeyInput Key;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Input { public uint Type; public InputData Data; }

    private const uint InjectionTag = 0x5254434C;
    internal const uint MouseReplayTag = 0x52544D53;
    private static readonly bool ProcessElevated = IsElevated(GetCurrentProcess()) == true;

    internal delegate nint Hook(int code, nuint message, nint data);
    internal delegate void WinEventProc(nint hook, uint eventId, nint window, int objectId, int childId, uint thread, uint time);

    [DllImport("user32")] internal static extern nint SetWinEventHook(uint first, uint last, nint module, WinEventProc callback, uint process, uint thread, uint flags);
    [DllImport("user32")] internal static extern bool UnhookWinEvent(nint hook);
    [DllImport("user32")] internal static extern uint GetDoubleClickTime();
    [DllImport("user32", SetLastError = true)] internal static extern nint SetWindowsHookExW(int id, Hook callback, nint module, uint thread);
    [DllImport("user32")] internal static extern bool UnhookWindowsHookEx(nint hook);
    [DllImport("user32")] internal static extern nint CallNextHookEx(nint hook, int code, nuint message, nint data);
    [DllImport("user32")] internal static extern int GetMessageW(out Message message, nint window, uint min, uint max);
    [DllImport("user32")] internal static extern bool PeekMessageW(out Message message, nint window, uint min, uint max, uint remove);
    [DllImport("user32")] internal static extern bool PostThreadMessageW(uint thread, uint message, nuint wParam, nint lParam);
    [DllImport("user32")] internal static extern bool PostMessageW(nint window, uint message, nuint wParam, nint lParam);
    [DllImport("user32")] internal static extern nuint SetTimer(nint window, nuint timer, uint interval, nint callback);
    [DllImport("user32")] internal static extern bool KillTimer(nint window, nuint timer);
    [DllImport("kernel32")] internal static extern uint GetCurrentThreadId();
    [DllImport("kernel32")] internal static extern nint GetModuleHandleW(nint module);
    [DllImport("kernel32")] private static extern nint GetCurrentProcess();
    [DllImport("kernel32")] private static extern nint OpenProcess(uint access, bool inherit, uint processId);
    [DllImport("kernel32")] private static extern bool CloseHandle(nint handle);
    [DllImport("advapi32")] private static extern bool OpenProcessToken(nint process, uint access, out nint token);
    [DllImport("advapi32")] private static extern bool GetTokenInformation(nint token, int kind, out int value, int length, out int required);
    [DllImport("user32")] internal static extern nint GetForegroundWindow();
    [DllImport("user32")] private static extern bool GetGUIThreadInfo(uint thread, ref GuiThreadInfo info);
    [DllImport("user32")] private static extern nint GetShellWindow();
    [DllImport("user32")] private static extern nint GetDesktopWindow();
    [DllImport("user32", CharSet = CharSet.Unicode, ExactSpelling = true)] private static extern int GetClassNameW(nint window, StringBuilder name, int capacity);
    [DllImport("user32")] internal static extern nint WindowFromPoint(Point point);
    [DllImport("user32")] internal static extern nint GetAncestor(nint window, uint flags);
    [DllImport("user32")] internal static extern uint GetWindowThreadProcessId(nint window, out uint process);
    [DllImport("user32")] internal static extern short GetAsyncKeyState(int key);
    [DllImport("user32")] internal static extern bool GetCursorPos(out Point point);
    [DllImport("user32")] internal static extern nint MonitorFromPoint(Point point, uint flags);
    [DllImport("user32")] internal static extern bool GetMonitorInfoW(nint monitor, ref MonitorInfo info);
    [DllImport("shcore")] internal static extern int GetDpiForMonitor(nint monitor, int type, out uint x, out uint y);
    internal const int HotkeyMessage = 0x0312;
    internal const uint ModAlt = 0x0001, ModControl = 0x0002, ModShift = 0x0004, ModWin = 0x0008, ModNoRepeat = 0x4000;
    [DllImport("user32")] internal static extern bool RegisterHotKey(nint window, int id, uint modifiers, uint key);
    [DllImport("user32")] internal static extern bool UnregisterHotKey(nint window, int id);
    [DllImport("user32")] internal static extern bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint flags);
    [DllImport("user32")] internal static extern uint GetDpiForWindow(nint window);
    [DllImport("user32")] internal static extern uint GetClipboardSequenceNumber();
    [DllImport("user32")] internal static extern nint GetClipboardOwner();
    [DllImport("user32", SetLastError = true)] private static extern uint SendInput(uint count, Input[] input, int size);

    internal static nint RootAt(Point point) => GetAncestor(WindowFromPoint(point), 2);

    internal static uint ProcessOf(nint window)
    {
        GetWindowThreadProcessId(window, out uint process);
        return process;
    }

    internal static nint FocusedControl(nint window)
    {
        var info = new GuiThreadInfo { Size = (uint)Marshal.SizeOf<GuiThreadInfo>() };
        return GetGUIThreadInfo(0, ref info) && info.Active == window && info.Focus != 0 &&
            GetAncestor(info.Focus, 2) == window ? info.Focus : 0;
    }

    internal static bool IsShellSurface(nint window, nint hit)
    {
        if (window == GetDesktopWindow() || ProcessOf(window) == ProcessOf(GetShellWindow()))
            return true;

        string name = WindowClass(window);
        if (name is "Progman" or "WorkerW" or "CabinetWClass" or "ExploreWClass" or "#32768" || IsTaskbarClass(name))
            return true;

        // Open/Save dialogs host Explorer views inside another application's window.
        if (name == "#32770")
        {
            for (nint child = hit; child != 0 && child != window; child = GetAncestor(child, 1))
                if (WindowClass(child) is "SHELLDLL_DefView" or "NamespaceTreeControl" or "DirectUIHWND")
                    return true;
        }
        return false;
    }

    internal static bool IsTaskbar(nint window) => IsTaskbarClass(WindowClass(window));

    private static bool IsTaskbarClass(string name) =>
        name is "Shell_TrayWnd" or "Shell_SecondaryTrayWnd" or "NotifyIconOverflowWindow" or "TopLevelWindowForOverflowXamlIsland";

    private static string WindowClass(nint window)
    {
        var name = new StringBuilder(64);
        GetClassNameW(window, name, name.Capacity);
        return name.ToString();
    }

    internal static bool CanReplayFor(uint processId)
    {
        nint process = OpenProcess(0x1000, false, processId); // PROCESS_QUERY_LIMITED_INFORMATION
        if (process == 0)
            return false;

        try { return IsElevated(process) is { } elevated && (!elevated || ProcessElevated); }
        finally { CloseHandle(process); }
    }

    private static bool? IsElevated(nint process)
    {
        if (!OpenProcessToken(process, 0x0008, out nint token))
            return null;

        try { return GetTokenInformation(token, 20, out int value, sizeof(int), out _) ? value != 0 : null; }
        finally { CloseHandle(token); }
    }

    internal static bool ReplayMouse(MouseGesture.Button button, bool down, bool up)
    {
        (uint press, uint release, uint data) = button switch
        {
            MouseGesture.Button.Right => (0x0008u, 0x0010u, 0u),
            MouseGesture.Button.Middle => (0x0020u, 0x0040u, 0u),
            MouseGesture.Button.Back => (0x0080u, 0x0100u, 1u),
            MouseGesture.Button.Forward => (0x0080u, 0x0100u, 2u),
            _ => throw new ArgumentOutOfRangeException(nameof(button))
        };

        Input[] inputs = down && up ? [Mouse(press), Mouse(release)] : [Mouse(down ? press : release)];
        int size = Marshal.SizeOf<Input>();
        uint sent = SendInput((uint)inputs.Length, inputs, size);
        if (sent == 1 && inputs.Length == 2)
            SendInput(1, [inputs[1]], size);
        return sent == inputs.Length;

        Input Mouse(uint flags) => new()
        {
            Data = new InputData { Mouse = new MouseInput { Flags = flags, Data = data, ExtraInfo = MouseReplayTag } }
        };
    }

    internal static bool Copy(nint window, nint focus)
    {
        // In terminals Ctrl+C can interrupt a command if the selection has disappeared.
        if (focus == 0 || WindowClass(window) is "ConsoleWindowClass" or "CASCADIA_HOSTING_WINDOW_CLASS" or "mintty" or "PuTTY")
            return false;

        const ushort control = 0x11, c = 0x43;
        if ((GetAsyncKeyState(control) & 0x8000) != 0 || (GetAsyncKeyState(0x10) & 0x8000) != 0 ||
            (GetAsyncKeyState(0x12) & 0x8000) != 0 || (GetAsyncKeyState(c) & 0x8000) != 0 ||
            (GetAsyncKeyState(0x5B) & 0x8000) != 0 || (GetAsyncKeyState(0x5C) & 0x8000) != 0 ||
            FocusedControl(window) != focus)
            return false;

        Input[] inputs = [Key(control, 0), Key(c, 0), Key(c, 2), Key(control, 2)];
        var size = Marshal.SizeOf<Input>();
        uint sent = SendInput((uint)inputs.Length, inputs, size);
        if (sent == 2)
            SendInput(2, [Key(c, 2), Key(control, 2)], size);
        else if (sent is 1 or 3)
            SendInput(1, [Key(control, 2)], size);
        return sent == inputs.Length;
    }

    private static Input Key(ushort key, uint flags) => new()
    {
        Type = 1,
        Data = new InputData { Key = new KeyInput { Key = key, Flags = flags, ExtraInfo = InjectionTag } }
    };
}
