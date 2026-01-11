using System;
using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace WpfApp3.Services
{
    public class ClipboardMonitorService : IDisposable
    {
        private const int WM_CLIPBOARDUPDATE = 0x031D;

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool AddClipboardFormatListener(IntPtr hwnd);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool RemoveClipboardFormatListener(IntPtr hwnd);

        private IntPtr _windowHandle;
        private HwndSource _source;

        public event Action OnClipboardUpdate;

        public bool StartMonitoring(IntPtr windowHandle)
        {
            _windowHandle = windowHandle;
            if (_windowHandle == IntPtr.Zero) return false;

            _source = HwndSource.FromHwnd(_windowHandle);
            if (_source == null) return false;

            _source.AddHook(HwndHook);
            return AddClipboardFormatListener(_windowHandle);
        }

        public void StopMonitoring()
        {
            if (_source != null)
            {
                _source.RemoveHook(HwndHook);
                _source = null;
            }

            if (_windowHandle != IntPtr.Zero)
            {
                RemoveClipboardFormatListener(_windowHandle);
                _windowHandle = IntPtr.Zero;
            }
        }

        private IntPtr HwndHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_CLIPBOARDUPDATE)
            {
                OnClipboardUpdate?.Invoke();
                handled = true;
            }
            return IntPtr.Zero;
        }

        public void Dispose()
        {
            StopMonitoring();
        }
    }
}