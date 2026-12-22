using System;
using System.Windows.Media;

namespace ROBRUNRedux
{
    // Мультяшное небо: градиент и пушистые облака со светлым краем снизу
    public static class CloudSky
    {
        public static byte[] Render(int w, int h)
        {
            if (Settings.SkyPreset == 3) return Storm(w, h);

            (Color top, Color low, Color cloud, Color rim) = Settings.SkyPreset switch
            {
                0 => (C(60, 130, 225), C(185, 225, 255), C(240, 248, 255), C(255, 255, 255)),
                1 => (C(5, 6, 22), C(28, 18, 52), C(55, 35, 105), C(175, 120, 235)),
                2 => (C(150, 60, 130), C(255, 165, 120), C(170, 55, 110), C(255, 205, 150)),
                -1 when Settings.SkyColor != C(75, 0, 130) =>
                    (Mix(Settings.SkyColor, Colors.Black, 0.3), Mix(Settings.SkyColor, Colors.White, 0.45),
                     Mix(Settings.SkyColor, Colors.Black, 0.1), Mix(Settings.SkyColor, Colors.White, 0.65)),
                _ => (C(98, 98, 180), C(240, 170, 215), C(128, 80, 170), C(255, 184, 205))
            };

            var art = new byte[w * h * 4];
            for (int y = 0; y < h; y++)
            {
                Color c = Mix(top, low, Math.Min(1, y / (h * 0.62)));
                for (int x = 0; x < w; x++) Put(art, (y * w + x) * 4, c);
            }

            if (Settings.SkyPreset == 1) // ночь: звёзды
            {
                var stars = new Random(9);
                for (int k = 0; k < 650; k++)
                {
                    int x = stars.Next(1, w - 1), y = stars.Next(1, (int)(h * 0.75));
                    byte v = (byte)stars.Next(110, 256);
                    Put(art, (y * w + x) * 4, C((byte)(v * 0.85), (byte)(v * 0.9), 255));
                    if (k % 45 == 0)
                        foreach (int d in new[] { -1, 1, -w, w }) Put(art, (y * w + x + d) * 4, C(120, 150, 230));
                }
                return art;
            }

            // x, y (доли экрана), размер
            double[,] clouds =
            {
                { 0.07, 0.11, 1.5 }, { 0.90, 0.13, 1.35 }, { 0.53, 0.25, 1.0 }, { 0.17, 0.35, 1.05 },
                { 0.75, 0.37, 0.75 }, { 0.38, 0.09, 0.5 }, { 0.40, 0.45, 0.45 }, { 0.62, 0.50, 0.35 }, { 0.95, 0.47, 0.6 }
            };
            var random = new Random(5);
            for (int n = 0; n < clouds.GetLength(0); n++)
            {
                double cx = clouds[n, 0] * w, cy = clouds[n, 1] * h, s = clouds[n, 2] * h * 0.1;
                var puff = new (double X, double Y, double R)[11];
                for (int k = 0; k < puff.Length; k++)
                {
                    double t = k / 10.0 * 2 - 1;
                    double r = s * (1 - 0.6 * Math.Abs(t)) * (0.7 + 0.5 * random.NextDouble());
                    puff[k] = (cx + t * s * 3, cy - r * 0.45, r);
                }

                bool Inside(double x, double y)
                {
                    if (y > cy + s * 0.25) return false; // плоский низ
                    foreach (var p in puff)
                        if ((x - p.X) * (x - p.X) + (y - p.Y) * (y - p.Y) < p.R * p.R) return true;
                    return false;
                }

                for (int y = Math.Max(0, (int)(cy - s * 2)); y < Math.Min(h, (int)(cy + s)); y++)
                    for (int x = (int)(cx - s * 5); x < (int)(cx + s * 5); x++)
                    {
                        if (!Inside(x, y)) continue;
                        double wave = Math.Sin(x * 0.22 + n) * s * 0.08;
                        Color c = !Inside(x, y + s * 0.2 + wave) ? rim
                                : Mix(cloud, top, Math.Clamp((cy - y) / (s * 3), 0, 0.5));
                        Put(art, (y * w + (x % w + w) % w) * 4, c);
                    }
            }
            return art;
        }

        // Грозовое небо: мягкие тёмные тучи из шума, без квадратных краёв
        static byte[] Storm(int w, int h)
        {
            var art = new byte[w * h * 4];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    double u = x / (double)w, v = y / (double)h;
                    double dark = Smooth(0.42, 0.72, Fbm(u * 5, v * 9, 5, 1));
                    double light = Smooth(0.52, 0.80, Fbm(u * 7, v * 14, 7, 2));
                    Color c = Mix(C(84, 88, 96), C(168, 168, 172), Math.Min(1, v / 0.6));
                    c = Mix(c, C(196, 198, 204), light * 0.7);
                    c = Mix(c, C(26, 28, 34), dark * 0.92);
                    Put(art, (y * w + x) * 4, c);
                }
            return art;
        }

        static double Fbm(double x, double y, int period, int seed)
        {
            double sum = 0, amp = 0.5;
            for (int o = 0; o < 5; o++, amp *= 0.5, x *= 2, y *= 2, period *= 2)
            {
                int xi = (int)x, yi = (int)y;
                double fx = x - xi, fy = y - yi;
                fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
                double a = Hash(xi % period, yi, seed + o), b = Hash((xi + 1) % period, yi, seed + o);
                double c = Hash(xi % period, yi + 1, seed + o), d = Hash((xi + 1) % period, yi + 1, seed + o);
                sum += amp * ((a + (b - a) * fx) * (1 - fy) + (c + (d - c) * fx) * fy);
            }
            return sum;
        }

        static double Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint n = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                n = (n ^ (n >> 13)) * 1274126177u;
                return ((n ^ (n >> 16)) & 0xFFFF) / 65535.0;
            }
        }

        static double Smooth(double from, double to, double x)
        {
            double t = Math.Clamp((x - from) / (to - from), 0, 1);
            return t * t * (3 - 2 * t);
        }

        static Color C(byte r, byte g, byte b) => Color.FromRgb(r, g, b);
        static Color Mix(Color a, Color b, double t) =>
            C((byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t));
        static void Put(byte[] art, int i, Color c) { art[i] = c.B; art[i + 1] = c.G; art[i + 2] = c.R; art[i + 3] = 255; }
    }
}
