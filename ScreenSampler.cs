using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace ROBRUNRedux
{
    public class ScreenSampler : IDisposable
    {
        private Bitmap? _smallBmp;
        private Graphics? _gfx;
        private byte[] _rgb = Array.Empty<byte>();
        private byte[] _prevMask = Array.Empty<byte>();
        private byte[] _tmpMask = Array.Empty<byte>();

        public (byte R, byte G, byte B) AverageSkyColor { get; private set; } = (20, 35, 70);

        public void Capture(int w, int h, double maxRatio)
        {
            if (_smallBmp == null || _smallBmp.Width != w || _smallBmp.Height != h)
            {
                Dispose();
                _smallBmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
                _gfx = Graphics.FromImage(_smallBmp);
                _rgb = new byte[w * h * 3];
                _prevMask = new byte[w * h];
                _tmpMask = new byte[w * h];
            }

            int screenW = (int)SystemParameters.PrimaryScreenWidth;
            int screenH = (int)SystemParameters.PrimaryScreenHeight;
            _gfx!.CopyFromScreen(0, 0, 0, 0, new Size(screenW, screenH), CopyPixelOperation.SourceCopy);
        }

        // Заглушка под SystemParameters, чтобы не тянуть WPF в этот класс
        private static class SystemParameters
        {
            public static double PrimaryScreenWidth => System.Windows.SystemParameters.PrimaryScreenWidth;
            public static double PrimaryScreenHeight => System.Windows.SystemParameters.PrimaryScreenHeight;
        }

        public void BuildSkyMask(byte[] outMask)
        {
            if (_smallBmp == null) return;
            int w = _smallBmp.Width;
            int h = _smallBmp.Height;

            var data = _smallBmp.LockBits(new Rectangle(0, 0, w, h),
                ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            int stride = data.Stride;
            byte[] raw = new byte[stride * h];
            Marshal.Copy(data.Scan0, raw, 0, raw.Length);
            _smallBmp.UnlockBits(data);

            int maxY = (int)(h * 0.55); // небо только в верхней части
            int cx = w / 2, cy = h / 2;
            int crossW = Math.Max(20, w / 18);
            int crossH = Math.Max(20, h / 18);

            // 1. Кандидаты в небо
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int idx = y * w + x;
                    int p = y * stride + x * 4;
                    byte b = raw[p];
                    byte g = raw[p + 1];
                    byte r = raw[p + 2];

                    _rgb[idx * 3] = r;
                    _rgb[idx * 3 + 1] = g;
                    _rgb[idx * 3 + 2] = b;

                    bool inCrosshair = Math.Abs(x - cx) < crossW && Math.Abs(y - cy) < crossH;
                    bool ok = y < maxY && !inCrosshair && IsSkyCandidate(r, g, b);
                    _tmpMask[idx] = ok ? (byte)255 : (byte)0;
                }
            }

            // 2. Связность сверху вниз (два прохода)
            // Дом/потолок сверху не пройдут -> маска = 0
            for (int pass = 0; pass < 2; pass++)
            {
                for (int y = 0; y < maxY; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        int idx = y * w + x;
                        if (_tmpMask[idx] == 0) continue;

                        bool connected;
                        if (y == 0)
                        {
                            connected = true; // верхняя кромка
                        }
                        else
                        {
                            byte up = _tmpMask[(y - 1) * w + x];
                            byte left = x > 0 ? _tmpMask[y * w + (x - 1)] : (byte)0;
                            byte right = x < w - 1 ? _tmpMask[y * w + (x + 1)] : (byte)0;
                            connected = up == 255 || left == 255 || right == 255;
                        }

                        if (!connected)
                            _tmpMask[idx] = 0;
                    }
                }
            }

            // 3. Эрозия 1px (защита контура персонажа/столбов)
            for (int y = 1; y < maxY - 1; y++)
            {
                for (int x = 1; x < w - 1; x++)
                {
                    int idx = y * w + x;
                    if (_tmpMask[idx] == 0)
                    {
                        outMask[idx] = 0;
                        continue;
                    }

                    byte min = 255;
                    for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        byte m = _tmpMask[(y + dy) * w + (x + dx)];
                        if (m < min) min = m;
                    }
                    outMask[idx] = min;
                }
            }

            // 4. Box blur 3x3 + временное сглаживание
            for (int y = 1; y < h - 1; y++)
            {
                for (int x = 1; x < w - 1; x++)
                {
                    int idx = y * w + x;
                    if (idx >= outMask.Length) continue;

                    int sum = 0;
                    for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                        sum += outMask[(y + dy) * w + (x + dx)];

                    byte blurred = (byte)(sum / 9);
                    byte smooth = (byte)((blurred * 0.7) + (_prevMask[idx] * 0.3));
                    _prevMask[idx] = smooth;
                    outMask[idx] = smooth;
                }
            }

            // 5. Средний цвет неба для подстройки палитры
            long sr = 0, sg = 0, sb = 0, count = 0;
            for (int i = 0; i < w * h; i++)
            {
                if (outMask[i] > 128)
                {
                    sr += _rgb[i * 3];
                    sg += _rgb[i * 3 + 1];
                    sb += _rgb[i * 3 + 2];
                    count++;
                }
            }
            if (count > 0)
                AverageSkyColor = ((byte)(sr / count), (byte)(sg / count), (byte)(sb / count));
        }

        private static bool IsSkyCandidate(byte r, byte g, byte b)
        {
            int max = Math.Max(r, Math.Max(g, b));
            int min = Math.Min(r, Math.Min(g, b));
            int delta = max - min;

            if (max < 40 || max > 240) return false;
            if (delta < 24) return false;       // серый/белый шум
            if (b <= r + 14) return false;      // не сине-голубой/фиолетовый
            if (b < g - 8) return false;        // не зелёный
            return true;
        }

        public void Dispose()
        {
            _gfx?.Dispose();
            _smallBmp?.Dispose();
            _gfx = null;
            _smallBmp = null;
        }
    }
}
