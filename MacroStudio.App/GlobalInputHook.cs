using System.Diagnostics;
using System.Runtime.InteropServices;

namespace MacroStudio.App;

public sealed class GlobalInputHook : IDisposable
{
    public event Action<MacroEvent>? Input;
    private IntPtr _mouseHook, _keyHook;
    private LowLevelMouseProc? _mouseProc;
    private LowLevelKeyboardProc? _keyProc;
    private long _started;
    private Point _lastMove = new(-9999, -9999);
    private long _lastMoveTick;

    private const int WH_KEYBOARD_LL = 13, WH_MOUSE_LL = 14;
    private const int WM_MOUSEMOVE = 0x0200, WM_LBUTTONDOWN = 0x0201, WM_LBUTTONUP = 0x0202,
        WM_RBUTTONDOWN = 0x0204, WM_RBUTTONUP = 0x0205, WM_MBUTTONDOWN = 0x0207,
        WM_MBUTTONUP = 0x0208, WM_MOUSEWHEEL = 0x020A;
    private const int WM_KEYDOWN = 0x0100, WM_KEYUP = 0x0101, WM_SYSKEYDOWN = 0x0104, WM_SYSKEYUP = 0x0105;

    private delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);
    private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);
    [StructLayout(LayoutKind.Sequential)] private struct MSLLHOOKSTRUCT { public Point pt; public uint mouseData, flags, time; public IntPtr extra; }
    [StructLayout(LayoutKind.Sequential)] private struct KBDLLHOOKSTRUCT { public uint vkCode, scanCode, flags, time; public IntPtr extra; }

    [DllImport("user32.dll", SetLastError = true)] private static extern IntPtr SetWindowsHookEx(int id, Delegate callback, IntPtr module, uint threadId);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool UnhookWindowsHookEx(IntPtr hook);
    [DllImport("user32.dll")] private static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr wParam, IntPtr lParam);
    [DllImport("kernel32.dll", CharSet = CharSet.Auto)] private static extern IntPtr GetModuleHandle(string? name);

    public void Start()
    {
        _started = Stopwatch.GetTimestamp();
        _mouseProc = MouseCallback; _keyProc = KeyboardCallback;
        IntPtr module = GetModuleHandle(null);
        _mouseHook = SetWindowsHookEx(WH_MOUSE_LL, _mouseProc, module, 0);
        _keyHook = SetWindowsHookEx(WH_KEYBOARD_LL, _keyProc, module, 0);
        if (_mouseHook == IntPtr.Zero || _keyHook == IntPtr.Zero)
        {
            Dispose();
            throw new InvalidOperationException("Could not install global input hooks. Try running the app normally and check security software.");
        }
    }

    private long ElapsedMs => (long)((Stopwatch.GetTimestamp() - _started) * 1000.0 / Stopwatch.Frequency);
    private void Emit(MacroEventType type, int x = 0, int y = 0, int data = 0) =>
        Input?.Invoke(new MacroEvent { Type = type, AtMs = ElapsedMs, X = x, Y = y, Data = data });

    private IntPtr MouseCallback(int code, IntPtr wp, IntPtr lp)
    {
        if (code >= 0)
        {
            var m = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lp);
            int msg = wp.ToInt32();
            switch (msg)
            {
                case WM_MOUSEMOVE:
                    long now = Stopwatch.GetTimestamp();
                    if (Math.Abs(m.pt.X - _lastMove.X) + Math.Abs(m.pt.Y - _lastMove.Y) >= 3 &&
                        (now - _lastMoveTick) * 1000.0 / Stopwatch.Frequency >= 12)
                    {
                        _lastMove = m.pt; _lastMoveTick = now; Emit(MacroEventType.MouseMove, m.pt.X, m.pt.Y);
                    }
                    break;
                case WM_LBUTTONDOWN: Emit(MacroEventType.MouseDown, m.pt.X, m.pt.Y, 1); break;
                case WM_LBUTTONUP: Emit(MacroEventType.MouseUp, m.pt.X, m.pt.Y, 1); break;
                case WM_RBUTTONDOWN: Emit(MacroEventType.MouseDown, m.pt.X, m.pt.Y, 2); break;
                case WM_RBUTTONUP: Emit(MacroEventType.MouseUp, m.pt.X, m.pt.Y, 2); break;
                case WM_MBUTTONDOWN: Emit(MacroEventType.MouseDown, m.pt.X, m.pt.Y, 3); break;
                case WM_MBUTTONUP: Emit(MacroEventType.MouseUp, m.pt.X, m.pt.Y, 3); break;
                case WM_MOUSEWHEEL: Emit(MacroEventType.MouseWheel, m.pt.X, m.pt.Y, (short)(m.mouseData >> 16)); break;
            }
        }
        return CallNextHookEx(_mouseHook, code, wp, lp);
    }

    private IntPtr KeyboardCallback(int code, IntPtr wp, IntPtr lp)
    {
        if (code >= 0)
        {
            int msg = wp.ToInt32(); var k = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lp);
            if (msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN) Emit(MacroEventType.KeyDown, data: (int)k.vkCode);
            else if (msg == WM_KEYUP || msg == WM_SYSKEYUP) Emit(MacroEventType.KeyUp, data: (int)k.vkCode);
        }
        return CallNextHookEx(_keyHook, code, wp, lp);
    }

    public void Dispose()
    {
        if (_mouseHook != IntPtr.Zero) { UnhookWindowsHookEx(_mouseHook); _mouseHook = IntPtr.Zero; }
        if (_keyHook != IntPtr.Zero) { UnhookWindowsHookEx(_keyHook); _keyHook = IntPtr.Zero; }
        _mouseProc = null; _keyProc = null;
    }
}
