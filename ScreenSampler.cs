using System;
using System.Runtime.InteropServices;
using System.Windows.Media;

namespace ROBRUNRedux
{
    public class ScreenSampler : IDisposable
    {
        [DllImport("user32.dll")]
        private static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateCompatibleDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateCompatibleBitmap(IntPtr hdc, int nWidth, int nHeight);

        [DllImport("gdi32.dll")]
        private static extern IntPtr SelectObject(IntPtr hdc, IntPtr hgdiobj);

        [DllImport("gdi32.dll")]
        private static extern bool BitBlt(IntPtr hdcDest, int xDest, int yDest, int w, int h,
            IntPtr hdcSrc, int xSrc, int ySrc, int rop);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr hObject);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        private static extern int GetDIBits(IntPtr hdc, IntPtr hbmp, uint uStartScan, uint cScanLines,
            byte[] lpvBits, ref BITMAPINFO lpbmi, uint uUsage);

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
        }

        private const int SRCCOPY = 0x00CC0020;
        private const uint DIB_RGB_COLORS = 0;

        private byte[] _pixels;
        private int _w, _h;

        public double SkyCoverage { get; private set; }
        public Color AverageSkyColor { get; private set; } = Color.FromRgb(30, 50, 90);
        public bool IsInterior { get; private set; }

        public void Capture(int width, int height)
        {
            _w = Math.Max(8, width);
            _h = Math.Max(8, height);

            // Берём только верхнюю часть экрана (небо)
            int sampleH = Math.Max(8, _h / 3);
            int sampleW = _w;

            IntPtr hdcScreen = GetDC(IntPtr.Zero);
            IntPtr hdcMem = CreateCompatibleDC(hdcScreen);
            IntPtr hBitmap = CreateCompatibleBitmap(hdcScreen, sampleW, sampleH);
            IntPtr old = SelectObject(hdcMem, hBitmap);

            // Масштабируем с полного экрана
            int screenW = (int)System.Windows.SystemParameters.PrimaryScreenWidth;
            int screenH = (int)System.Windows.SystemParameters.PrimaryScreenHeight;
            int srcH = screenH / 3;

            BitBlt(hdcMem, 0, 0, sampleW, sampleH, hdcScreen, 0, 0, SRCCOPY);

            _pixels = new byte[sampleW * sampleH * 4];

            var bmi = new BITMAPINFO();
            bmi.bmiHeader.biSize = (uint)Marshal.SizeOf<BITMAPINFOHEADER>();
            bmi.bmiHeader.biWidth = sampleW;
            bmi.bmiHeader.biHeight = -sampleH; // top-down
            bmi.bmiHeader.biPlanes = 1;
            bmi.bmiHeader.biBitCount = 32;
            bmi.bmiHeader.biCompression = 0;

            GetDIBits(hdcMem, hBitmap, 0, (uint)sampleH, _pixels, ref bmi, DIB_RGB_COLORS);

            SelectObject(hdcMem, old);
            DeleteObject(hBitmap);
            DeleteDC(hdcMem);
            ReleaseDC(IntPtr.Zero, hdcScreen);

            AnalyzeSky(sampleW, sampleH);
        }

        private void AnalyzeSky(int w, int h)
        {
            if (_pixels == null || _pixels.Length == 0)
            {
                SkyCoverage = 0;
                IsInterior = true;
                return;
            }

            long sumR = 0, sumG = 0, sumB = 0;
            int skyPixels = 0;
            int total = w * h;

            for (int i = 0; i < total; i++)
            {
                int idx = i * 4;
                byte b = _pixels[idx];
                byte g = _pixels[idx + 1];
                byte r = _pixels[idx + 2];

                // Простая эвристика "небо": относительно яркий и синеватый / серый
                int brightness = (r + g + b) / 3;
                bool looksLikeSky = brightness > 40 && b >= r - 15 && b >= g - 20;

                if (looksLikeSky)
                {
                    skyPixels++;
                    sumR += r;
                    sumG += g;
                    sumB += b;
                }
            }

            SkyCoverage = total > 0 ? (double)skyPixels / total : 0;
            IsInterior = SkyCoverage < 0.08;

            if (skyPixels > 10)
            {
                AverageSkyColor = Color.FromRgb(
                    (byte)(sumR / skyPixels),
                    (byte)(sumG / skyPixels),
                    (byte)(sumB / skyPixels));
            }
        }

        public void BuildSkyMask(byte[] maskBuffer)
        {
            if (maskBuffer == null || _pixels == null) return;

            int maskLen = maskBuffer.Length;
            int srcLen = _pixels.Length / 4;
            int sampleH = Math.Max(1, _h / 3);

            // Заполняем маску: верх — небо, низ — 0
            for (int y = 0; y < _h; y++)
            {
                for (int x = 0; x < _w; x++)
                {
                    int mi = y * _w + x;
                    if (mi >= maskLen) continue;

                    if (y < sampleH)
                    {
                        // Берём из сэмпла
                        int sy = Math.Min(y, sampleH - 1);
                        int sx = Math.Min(x, _w - 1);
                        int si = (sy * _w + sx) * 4;
                        if (si + 2 >= _pixels.Length)
                        {
                            maskBuffer[mi] = 0;
                            continue;
                        }

                        byte b = _pixels[si];
                        byte g = _pixels[si + 1];
                        byte r = _pixels[si + 2];
                        int brightness = (r + g + b) / 3;
                        bool sky = brightness > 40 && b >= r - 15;
                        maskBuffer[mi] = sky ? (byte)255 : (byte)0;
                    }
                    else
                    {
                        // Ниже — плавно гасим
                        float t = 1f - (float)(y - sampleH) / Math.Max(1, _h - sampleH);
                        maskBuffer[mi] = (byte)(Math.Clamp(t, 0, 1) * 40);
                    }
                }
            }
        }

        public void Dispose()
        {
            _pixels = null;
        }
    }
}
