using System;
using System.Runtime.InteropServices;
using System.Windows.Media;

namespace ROBRUNRedux
{
    public static class ScreenSampler
    {
        private const int COLORONCOLOR = 3;
        private const uint SRCCOPY = 0x00CC0020;

        [DllImport("user32.dll")] private static extern IntPtr GetDC(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);
        [DllImport("user32.dll")] private static extern int GetSystemMetrics(int nIndex);
        [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleDC(IntPtr hdc);
        [DllImport("gdi32.dll")] private static extern bool DeleteDC(IntPtr hdc);
        [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleBitmap(IntPtr hdc, int nWidth, int nHeight);
        [DllImport("gdi32.dll")] private static extern IntPtr SelectObject(IntPtr hdc, IntPtr hgdiobj);
        [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr hObject);
        [DllImport("gdi32.dll")] private static extern int SetStretchBltMode(IntPtr hdc, int iMode);
        [DllImport("gdi32.dll")] private static extern bool StretchBlt(
            IntPtr hdcDest, int xDest, int yDest, int wDest, int hDest,
            IntPtr hdcSrc, int xSrc, int ySrc, int wSrc, int hSrc, uint rop);
        [DllImport("gdi32.dll")] private static extern int GetDIBits(
            IntPtr hdc, IntPtr hbm, uint start, uint cLines,
            byte[] lpvBits, ref BITMAPINFO lpbmi, uint usage);
        [DllImport("gdi32.dll")] private static extern uint GetPixel(IntPtr hdc, int nXPos, int nYPos);

        [StructLayout(LayoutKind.Sequential)]
        private struct BITMAPINFOHEADER
        {
            public uint biSize;
            public int biWidth;
            public int biHeight;
            public ushort biPlanes;
            public ushort biBitCount;
            public uint biCompression;
            public uint biSizeImage;
            public int biXPelsPerMeter;
            public int biYPelsPerMeter;
            public uint biClrUsed;
            public uint biClrImportant;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct BITMAPINFO
        {
            public BITMAPINFOHEADER bmiHeader;
            public uint bmiColors0;
        }

        private static IntPtr _memDc;
        private static IntPtr _memBmp;
        private static IntPtr _oldObj;
        private static int _w;
        private static int _h;
        private static byte[] _raw;

        public static Color GetPixelAt(int x, int y)
        {
            IntPtr hdc = GetDC(IntPtr.Zero);
            if (hdc == IntPtr.Zero) return Colors.Black;

            try
            {
                uint colorRef = GetPixel(hdc, x, y);
                if (colorRef == 0xFFFFFFFF) return Colors.Black;

                byte r = (byte)(colorRef & 0xFF);
                byte g = (byte)((colorRef >> 8) & 0xFF);
                byte b = (byte)((colorRef >> 16) & 0xFF);
                return Color.FromRgb(r, g, b);
            }
            finally { ReleaseDC(IntPtr.Zero, hdc); }
        }

        public static bool CaptureDownscaled(int width, int height, byte[] rgbOut)
        {
            try
            {
                int sw = GetSystemMetrics(0);
                int sh = GetSystemMetrics(1);
                if (sw <= 0 || sh <= 0) return false;

                if (_memDc == IntPtr.Zero || _w != width || _h != height)
                {
                    ReleaseResources();

                    IntPtr screenDc = GetDC(IntPtr.Zero);
                    if (screenDc == IntPtr.Zero) return false;

                    _memDc = CreateCompatibleDC(screenDc);
                    _memBmp = CreateCompatibleBitmap(screenDc, width, height);
                    _oldObj = SelectObject(_memDc, _memBmp);
                    ReleaseDC(IntPtr.Zero, screenDc);

                    _w = width;
                    _h = height;
                    _raw = new byte[width * height * 4];
                }

                IntPtr srcDc = GetDC(IntPtr.Zero);
                if (srcDc == IntPtr.Zero) return false;

                try
                {
                    SetStretchBltMode(_memDc, COLORONCOLOR);
                    int srcH = (int)(sh * 0.72);
                    if (srcH < height) srcH = sh;
                    StretchBlt(_memDc, 0, 0, width, height, srcDc, 0, 0, sw, srcH, SRCCOPY);
                }
                finally { ReleaseDC(IntPtr.Zero, srcDc); }

                var bmi = new BITMAPINFO
                {
                    bmiHeader = new BITMAPINFOHEADER
                    {
                        biSize = (uint)Marshal.SizeOf<BITMAPINFOHEADER>(),
                        biWidth = width,
                        biHeight = -height,
                        biPlanes = 1,
                        biBitCount = 32,
                        biCompression = 0
                    }
                };

                GetDIBits(_memDc, _memBmp, 0, (uint)height, _raw, ref bmi, 0);

                for (int i = 0, j = 0; i < width * height; i++, j += 4)
                {
                    rgbOut[i * 3 + 0] = _raw[j + 2];
                    rgbOut[i * 3 + 1] = _raw[j + 1];
                    rgbOut[i * 3 + 2] = _raw[j + 0];
                }

                return true;
            }
            catch { return false; }
        }

        private static void ReleaseResources()
        {
            if (_memDc != IntPtr.Zero)
            {
                if (_oldObj != IntPtr.Zero) SelectObject(_memDc, _oldObj);
                DeleteDC(_memDc);
                _memDc = IntPtr.Zero;
            }

            if (_memBmp != IntPtr.Zero)
            {
                DeleteObject(_memBmp);
                _memBmp = IntPtr.Zero;
            }

            _oldObj = IntPtr.Zero;
        }
    }
}
