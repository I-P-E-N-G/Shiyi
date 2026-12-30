using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Keys = System.Windows.Forms.Keys;

namespace Shiyi;

internal sealed class MouseGesture(nint popupWindow) : IDisposable
{
    internal const int TranslateMessage = 0x8001;
    internal const int DismissMessage = 0x8002;
    internal const int ScrollMessage = 0x8003;
    private const uint SelectionReadMessage = 0x8004;
    private const uint TextSelectionChanged = 0x8014, SkipOwnProcess = 0x0002;
    private const uint SelectionLifetimeMs = 30_000;
    internal const int MinimumHold = 250, MaximumHold = 800, HoldStep = 50;

    internal enum Button { Right, Middle, Back, Forward }
    internal sealed record Trigger(Button Button, int HoldMilliseconds)
    {
        internal static readonly Trigger Default = new(Button.Right, 350);
    }

    internal sealed class Gesture(uint id, nint window, Native.Point point, int dragDistance, Button button)
    {
        private int _state;

        internal uint Id { get; } = id;
        internal nint Window { get; } = window;
        internal Native.Point Point { get; } = point;
        internal Button Button { get; } = button;
        internal bool Released { get; set; }
        internal bool SelectionRead { get; set; }
        internal bool IsPending => Volatile.Read(ref _state) == 0;
        internal bool TryAccept() => Interlocked.CompareExchange(ref _state, 1, 0) == 0;
        internal bool End() => Interlocked.Exchange(ref _state, 2) == 1;
        internal bool Moved(Native.Point current) =>
            Math.Abs(current.X - Point.X) > dragDistance || Math.Abs(current.Y - Point.Y) > dragDistance;
    }

    private readonly TaskCompletionSource _started = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private Thread? _thread;
    private uint _threadId, _nextGesture;
    private nuint _timer;
    private Gesture? _gesture;
    private Trigger? _trigger = Trigger.Default;
    private Button? _bufferedButton;
    private bool _replayedDrag;
    private nint _leftWindow, _selectionWindow;
    private Native.Point _leftPoint;
    private uint _leftTime, _selectionTime;
    private bool _selecting;

    internal void SetTrigger(Trigger? trigger) => Volatile.Write(ref _trigger, trigger);

    internal Task StartAsync()
    {
        _thread = new Thread(Run) { IsBackground = true, Name = "Mouse input" };
        _thread.Start();
        return _started.Task;
    }

    internal Gesture? PendingGesture(uint id)
    {
        var gesture = Volatile.Read(ref _gesture);
        return gesture is { IsPending: true } && gesture.Id == id ? gesture : null;
    }

    internal void SelectionRead(Gesture gesture) => Native.PostThreadMessageW(_threadId, SelectionReadMessage, gesture.Id, 0);

    private void Run()
    {
        Native.PeekMessageW(out _, 0, 0, 0, 0);
        _threadId = Native.GetCurrentThreadId();
        Native.Hook callback = ReceiveMouse;
        nint hook = Native.SetWindowsHookExW(14, callback, Native.GetModuleHandleW(0), 0);
        if (hook == 0)
        {
            _started.TrySetException(new Win32Exception(Marshal.GetLastWin32Error()));
            return;
        }

        Native.WinEventProc selectionChanged = OnTextSelectionChanged;
        nint selectionHook = Native.SetWinEventHook(TextSelectionChanged, TextSelectionChanged, 0,
            selectionChanged, 0, 0, SkipOwnProcess);
        _started.TrySetResult();
        try
        {
            while (Native.GetMessageW(out var message, 0, 0, 0) > 0)
            {
                if (message.Id == 0x0113 && _timer != 0 && message.WParam == _timer)
                    Fire();
                else if (message.Id == SelectionReadMessage && _gesture is { } gesture && gesture.Id == message.WParam)
                {
                    gesture.SelectionRead = true;
                    if (gesture.Released && !EndGesture() && Native.GetCursorPos(out var point))
                        ReplayClick(gesture, point);
                }
            }
        }
        finally
        {
            StopTimer();
            if (selectionHook != 0)
                Native.UnhookWinEvent(selectionHook);
            Native.UnhookWindowsHookEx(hook);
            if (_replayedDrag && _bufferedButton is { } button)
                Native.ReplayMouse(button, down: false, up: true);
            GC.KeepAlive(callback);
            GC.KeepAlive(selectionChanged);
        }
    }

    private nint ReceiveMouse(int code, nuint message, nint data)
    {
        if (code == 0 && (message != 0x0200 || _gesture is not null))
        {
            var mouse = Marshal.PtrToStructure<Native.MouseHookData>(data);
            if (mouse.ExtraInfo == Native.MouseReplayTag)
                return Native.CallNextHookEx(0, code, message, data);

            if (message is 0x020A or 0x020E) // WM_MOUSEWHEEL / WM_MOUSEHWHEEL
            {
                if (_gesture is { Released: false })
                    ForwardPendingPress(mouse.Point);
                if (message == 0x020A && Native.RootAt(mouse.Point) == popupWindow)
                {
                    int delta = unchecked((short)(mouse.MouseData >> 16));
                    if (Native.PostMessageW(popupWindow, ScrollMessage, unchecked((uint)delta), 0))
                        return 1;
                }
            }
            else if (HandleMouse((uint)message, mouse))
                return 1;
        }

        return Native.CallNextHookEx(0, code, message, data);
    }

    // Keep only the window and time. Reading the text itself waits for an intentional hold.
    private void OnTextSelectionChanged(nint hook, uint eventId, nint window, int objectId, int childId, uint thread, uint time)
    {
        if (window == 0 || KeyDown(Keys.LButton))
            return;

        nint root = Native.GetAncestor(window, 2);
        if (root != 0 && root == Native.GetForegroundWindow())
        {
            _selectionWindow = root;
            _selectionTime = time;
        }
    }

    private static bool KeyDown(Keys key) => (Native.GetAsyncKeyState((int)key) & 0x8000) != 0;

    private static bool IsChord(Button button) =>
        KeyDown(Keys.ShiftKey) || KeyDown(Keys.ControlKey) || KeyDown(Keys.Menu) || KeyDown(Keys.LWin) || KeyDown(Keys.RWin) ||
        KeyDown(Keys.LButton) || (button != Button.Right && KeyDown(Keys.RButton)) ||
        (button != Button.Middle && KeyDown(Keys.MButton)) || (button != Button.Back && KeyDown(Keys.XButton1)) ||
        (button != Button.Forward && KeyDown(Keys.XButton2));

    private bool NearLeftPress(Native.Point point) =>
        Math.Abs(point.X - _leftPoint.X) <= 3 && Math.Abs(point.Y - _leftPoint.Y) <= 3;

    private bool HandleMouse(uint message, Native.MouseHookData mouse)
    {
        var point = mouse.Point;
        if (message == 0x0202) // WM_LBUTTONUP
        {
            if (_leftWindow != 0 && (_selecting || !NearLeftPress(point)) && Native.RootAt(point) == _leftWindow)
            {
                _selectionWindow = _leftWindow;
                _selectionTime = mouse.Time;
            }
            return false;
        }
        if (message == 0x0200) // WM_MOUSEMOVE
        {
            if (_gesture is { Released: false } gesture && gesture.Moved(point))
                ForwardPendingPress(point);
            return false;
        }

        uint xButton = mouse.MouseData >> 16;
        Button? button = message switch
        {
            0x0204 or 0x0205 => Button.Right,  // WM_RBUTTONDOWN / WM_RBUTTONUP
            0x0207 or 0x0208 => Button.Middle, // WM_MBUTTONDOWN / WM_MBUTTONUP
            0x020B or 0x020C when xButton == 1 => Button.Back,
            0x020B or 0x020C when xButton == 2 => Button.Forward,
            _ => null
        };
        if (message is 0x0205 or 0x0208 or 0x020C)
            return button is { } released && ReleaseButton(released, point);
        if (button is null && message != 0x0201) // WM_LBUTTONDOWN
            return false;
        if (button is not null && button == _bufferedButton)
            return true;

        nint hit = Native.WindowFromPoint(point);
        nint target = Native.GetAncestor(hit, 2);
        bool selectionHint = target == _selectionWindow && unchecked(mouse.Time - _selectionTime) <= SelectionLifetimeMs;
        _selectionWindow = 0;
        if (message == 0x0201) // Drag, double click or Shift+click can select text in apps without accessibility events.
        {
            _selecting = KeyDown(Keys.ShiftKey) || (target == _leftWindow && NearLeftPress(point) &&
                unchecked(mouse.Time - _leftTime) <= Native.GetDoubleClickTime());
            _leftWindow = target;
            _leftPoint = point;
            _leftTime = mouse.Time;
        }

        uint process = Native.ProcessOf(target);
        if (target == 0 || process == Environment.ProcessId)
            return false;

        ForwardPendingPress(point);
        Native.PostMessageW(popupWindow, DismissMessage, 0, target);
        var trigger = Volatile.Read(ref _trigger);
        if (trigger is null || !selectionHint || button != trigger.Button || _bufferedButton is not null || target != Native.GetForegroundWindow() ||
            Native.IsShellSurface(target, hit) || IsChord(trigger.Button) || !Native.CanReplayFor(process))
            return false;

        _timer = Native.SetTimer(0, 0, (uint)trigger.HoldMilliseconds, 0);
        if (_timer == 0)
            return false;

        var pending = new Gesture(++_nextGesture, target, point, Math.Max(5, (int)Native.GetDpiForWindow(target) * 5 / 96), trigger.Button);
        Volatile.Write(ref _gesture, pending);
        // Suppress the matching release even if the trigger setting changes while the button is held.
        _bufferedButton = trigger.Button;
        return true;
    }

    private void ForwardPendingPress(Native.Point point)
    {
        if (_gesture is { } gesture && !EndGesture() && !gesture.Released &&
            Native.GetForegroundWindow() == gesture.Window && Native.RootAt(point) == gesture.Window)
            _replayedDrag = Native.ReplayMouse(gesture.Button, down: true, up: false);
    }

    private bool ReleaseButton(Button button, Native.Point point)
    {
        if (_bufferedButton != button)
            return false;

        _bufferedButton = null;
        if (_replayedDrag)
        {
            _replayedDrag = false;
            return Native.ReplayMouse(button, down: false, up: true);
        }

        var pressed = _gesture;
        if (pressed is { SelectionRead: false } && _timer == 0 && !pressed.Moved(point))
        {
            // Copy-based selection can finish after the button is released.
            pressed.Released = true;
            return true;
        }
        if (!EndGesture() && pressed is not null)
            ReplayClick(pressed, point);
        return true;
    }

    private void Fire()
    {
        if (_gesture is not { } gesture)
            return;

        if (Native.GetForegroundWindow() != gesture.Window || !Native.GetCursorPos(out var point) ||
            gesture.Moved(point) || Native.RootAt(point) != gesture.Window)
        {
            EndGesture();
            return;
        }

        StopTimer();
        if (IsChord(gesture.Button) || !Native.PostMessageW(popupWindow, TranslateMessage, gesture.Id, 0))
            ForwardPendingPress(point);
    }

    private bool EndGesture()
    {
        if (_gesture is not { } gesture)
            return false;

        Volatile.Write(ref _gesture, null);
        StopTimer();
        return gesture.End();
    }

    private static void ReplayClick(Gesture gesture, Native.Point point)
    {
        if (!gesture.Moved(point) && Native.GetForegroundWindow() == gesture.Window && Native.RootAt(point) == gesture.Window)
            Native.ReplayMouse(gesture.Button, down: true, up: true);
    }

    private void StopTimer()
    {
        if (_timer == 0)
            return;
        Native.KillTimer(0, _timer);
        _timer = 0;
    }

    public void Dispose()
    {
        if (_threadId != 0)
            Native.PostThreadMessageW(_threadId, 0x0012, 0, 0);
        _thread?.Join(TimeSpan.FromSeconds(1));
    }
}
