using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace Ordinacija.Helpers
{
    /// <summary>
    /// Makes it impossible to minimize a window (the minimize button is shown disabled).
    /// The maximize button stays, because a window without it is maximized by Windows over the whole
    /// screen, under the taskbar, instead of to the work area. Hiding both buttons was tried and is not
    /// reliable: after the window is hidden and shown again, or after a display change, it jumps back
    /// under the taskbar.
    /// </summary>
    public static class WindowButtons
    {
        private const int GWL_STYLE = -16;
        private const int WS_MINIMIZEBOX = 0x00020000;

        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOZORDER = 0x0004;
        private const uint SWP_NOACTIVATE = 0x0010;
        private const uint SWP_FRAMECHANGED = 0x0020;

        /// <summary>Call once, in the window's constructor.</summary>
        public static void DisableMinimize(Window window)
        {
            window.SourceInitialized += (sender, args) =>
            {
                var handle = new WindowInteropHelper(window).Handle;
                if (handle == IntPtr.Zero)
                    return;

                var style = GetWindowLong(handle, GWL_STYLE);
                SetWindowLong(handle, GWL_STYLE, style & ~WS_MINIMIZEBOX);

                // Make Windows redraw the title bar with the minimize button disabled.
                SetWindowPos(handle, IntPtr.Zero, 0, 0, 0, 0,
                    SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED);
            };
        }

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint flags);
    }
}
