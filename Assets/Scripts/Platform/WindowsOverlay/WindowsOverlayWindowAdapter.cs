using System;
using System.Runtime.InteropServices;

namespace OverlayHeroes.Platform.WindowsOverlay
{
    public sealed class WindowsOverlayWindowAdapter : IOverlayWindowAdapter
    {
        const int GwlExStyle = -20;
        const uint Layered = 0x00080000;
        const uint Transparent = 0x00000020;
        static readonly IntPtr Topmost = new IntPtr(-1);
        IntPtr window;

        [StructLayout(LayoutKind.Sequential)]
        struct Margins { public int Left, Right, Top, Bottom; }

        [DllImport("user32.dll")] static extern IntPtr GetActiveWindow();
        [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr hWnd, int index, uint value);
        [DllImport("user32.dll", SetLastError = true)] static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int width, int height, uint flags);
        [DllImport("Dwmapi.dll")] static extern uint DwmExtendFrameIntoClientArea(IntPtr hWnd, ref Margins margins);

        public void Initialize()
        {
            window = GetActiveWindow();
            if (window == IntPtr.Zero) return;
            Margins margins = new Margins { Left = -1 };
            DwmExtendFrameIntoClientArea(window, ref margins);
            SetWindowPos(window, Topmost, 0, 0, 0, 0, 0);
            SetClickThrough(true);
        }

        public void SetClickThrough(bool enabled)
        {
            if (window == IntPtr.Zero) return;
            SetWindowLong(window, GwlExStyle, Layered | (enabled ? Transparent : 0u));
        }
    }
}
