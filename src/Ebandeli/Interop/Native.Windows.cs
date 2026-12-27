using System.Runtime.InteropServices;
using System.Text;

namespace Ebandeli.Interop;

internal static partial class Native
{
    public const int WmMouseActivate = 0x0021;
    public const int MaNoActivate = 3;
    public const int GwlExStyle = -20;
    public const int WsExToolWindow = 0x00000080;
    public const int WsExNoActivate = 0x08000000;
    public const int SwHide = 0;
    public static readonly IntPtr HwndTopmost = new(-1);
    public const uint SwpNomove = 0x0001;
    public const uint SwpNosize = 0x0002;
    public const uint SwpNoactivate = 0x0010;
    public const uint SwpShowWindow = 0x0040;

    [DllImport("user32.dll")]
    public static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
    public static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
    public static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint uFlags);

    public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")]
    public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll")]
    public static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")]
    public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

    public static void AddExStyle(IntPtr hwnd, int style)
    {
        var current = GetWindowLongPtr(hwnd, GwlExStyle).ToInt64();
        SetWindowLongPtr(hwnd, GwlExStyle, new IntPtr(current | (uint)style));
    }

    // Windows ne laisse passer au premier plan que le programme qui a reçu la dernière frappe :
    // une touche neutre, sans effet, lève ce refus.
    public static void TakeForeground(IntPtr hwnd)
    {
        if (GetForegroundWindow() == hwnd)
            return;
        keybd_event(VkMenuMask, 0, 0, UIntPtr.Zero);
        keybd_event(VkMenuMask, 0, KeyeventfKeyup, UIntPtr.Zero);
        SetForegroundWindow(hwnd);
    }

    public static void RaiseTopmost(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero)
            return;
        SetWindowPos(hwnd, HwndTopmost, 0, 0, 0, 0, SwpNomove | SwpNosize | SwpNoactivate | SwpShowWindow);
    }
}
