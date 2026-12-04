using System.Runtime.InteropServices;

namespace MacroStudio.App;

// Working user-mode backend. A future VHF backend can implement IInputBackend.
public sealed class SendInputBackend : IInputBackend
{
    public string Name => "Windows SendInput (user mode)";

    private const uint INPUT_MOUSE = 0, INPUT_KEYBOARD = 1;
    private const uint MOUSEEVENTF_MOVE = 0x0001, MOUSEEVENTF_ABSOLUTE = 0x8000,
        MOUSEEVENTF_VIRTUALDESK = 0x4000, MOUSEEVENTF_LEFTDOWN = 0x0002,
        MOUSEEVENTF_LEFTUP = 0x0004, MOUSEEVENTF_RIGHTDOWN = 0x0008,
        MOUSEEVENTF_RIGHTUP = 0x0010, MOUSEEVENTF_MIDDLEDOWN = 0x0020,
        MOUSEEVENTF_MIDDLEUP = 0x0040, MOUSEEVENTF_WHEEL = 0x0800;
    private const uint KEYEVENTF_KEYUP = 0x0002;

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT { public uint type; public InputUnion U; }
    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)] public MOUSEINPUT mi;
        [FieldOffset(0)] public KEYBDINPUT ki;
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSEINPUT
    {
        public int dx, dy; public uint mouseData, dwFlags, time; public IntPtr dwExtraInfo;
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT
    {
        public ushort wVk, wScan; public uint dwFlags, time; public IntPtr dwExtraInfo;
    }
    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);
    [DllImport("user32.dll")] private static extern int GetSystemMetrics(int nIndex);

    public void Send(MacroEvent e)
    {
        INPUT input = new();
        if (e.Type is MacroEventType.KeyDown or MacroEventType.KeyUp)
        {
            input.type = INPUT_KEYBOARD;
            input.U.ki = new KEYBDINPUT { wVk = (ushort)e.Data, dwFlags = e.Type == MacroEventType.KeyUp ? KEYEVENTF_KEYUP : 0 };
        }
        else
        {
            input.type = INPUT_MOUSE;
            var mi = new MOUSEINPUT();
            switch (e.Type)
            {
                case MacroEventType.MouseMove:
                    int left = GetSystemMetrics(76), top = GetSystemMetrics(77);
                    int width = Math.Max(1, GetSystemMetrics(78)), height = Math.Max(1, GetSystemMetrics(79));
                    mi.dx = Math.Clamp((int)Math.Round((e.X - left) * 65535.0 / Math.Max(1, width - 1)), 0, 65535);
                    mi.dy = Math.Clamp((int)Math.Round((e.Y - top) * 65535.0 / Math.Max(1, height - 1)), 0, 65535);
                    mi.dwFlags = MOUSEEVENTF_MOVE | MOUSEEVENTF_ABSOLUTE | MOUSEEVENTF_VIRTUALDESK;
                    break;
                case MacroEventType.MouseDown:
                case MacroEventType.MouseUp:
                    bool down = e.Type == MacroEventType.MouseDown;
                    mi.dwFlags = e.Data switch
                    {
                        1 => down ? MOUSEEVENTF_LEFTDOWN : MOUSEEVENTF_LEFTUP,
                        2 => down ? MOUSEEVENTF_RIGHTDOWN : MOUSEEVENTF_RIGHTUP,
                        3 => down ? MOUSEEVENTF_MIDDLEDOWN : MOUSEEVENTF_MIDDLEUP,
                        _ => 0
                    };
                    break;
                case MacroEventType.MouseWheel:
                    mi.dwFlags = MOUSEEVENTF_WHEEL; mi.mouseData = unchecked((uint)e.Data);
                    break;
                default: return;
            }
            input.U.mi = mi;
        }
        uint sent = SendInput(1, new[] { input }, Marshal.SizeOf<INPUT>());
        if (sent != 1) throw new InvalidOperationException("Windows rejected input. Check app integrity level and target app permissions.");
    }
}
