using System;
using System.Runtime.InteropServices;

namespace ROBRUNRedux
{
    public static class ScreenSampler
    {
        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr w);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr w, IntPtr dc);
        [DllImport("user32.dll")] static extern int GetSystemMetrics(int i);
        [DllImport("gdi32.dll")] static extern int SetStretchBltMode(IntPtr dc, int mode);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
        [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr dc, ref Header h, uint usage, out IntPtr bits, IntPtr s, uint o);
        [DllImport("gdi32.dll")] static extern bool StretchBlt(IntPtr d, int x, int y, int w, int h, IntPtr s, int sx, int sy, int sw, int sh, uint rop);

        [StructLayout(LayoutKind.Sequential)]
        struct Header
        {
            public int Size, Width, Height;
            public short Planes, BitCount;
            public int Compression, SizeImage, X, Y, Used, Important;
        }

        static IntPtr _dc, _bits;

        // Весь экран в маленький кадр BGRA
        public static bool Capture(int w, int h, byte[] bgra)
        {
            IntPtr screen = GetDC(IntPtr.Zero);
            if (screen == IntPtr.Zero) return false;
            try
            {
                if (_dc == IntPtr.Zero)
                {
                    var head = new Header { Size = 40, Width = w, Height = -h, Planes = 1, BitCount = 32 };
                    IntPtr bmp = CreateDIBSection(screen, ref head, 0, out _bits, IntPtr.Zero, 0);
                    if (bmp == IntPtr.Zero) return false;
                    _dc = CreateCompatibleDC(screen);
                    SelectObject(_dc, bmp);
                }
                SetStretchBltMode(_dc, 3); // без этого Windows искажает цвета и на небе появляются полосы
                if (!StretchBlt(_dc, 0, 0, w, h, screen, 0, 0, GetSystemMetrics(0), GetSystemMetrics(1), 0x00CC0020))
                    return false;
                Marshal.Copy(_bits, bgra, 0, w * h * 4);
                return true;
            }
            finally { ReleaseDC(IntPtr.Zero, screen); }
        }
    }
}
