using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ROBRUNRedux
{
    /// <summary>
    /// Рендерер атмосферного неба: градиент, процедурные облака, звёзды, параллакс.
    /// Маска строится как сглаженная кривая горизонта + вертикальное затухание,
    /// поэтому никаких квадратных артефактов на объектах не возникает.
    /// </summary>
    public sealed class CloudSky
    {
        public const int GW = 160;
        public const int GH = 90;

        private readonly byte[] _frameRgb = new byte[GW * GH * 3];
        private readonly byte[] _pixels = new byte[GW * GH * 4];
        private readonly float[] _horizon = new float[GW];
        private readonly float[] _horizonSmooth = new float[GW];
        private readonly float[] _horizonTmp = new float[GW];
        private readonly float[] _columnAlpha = new float[GW * GH];

        private readonly Random _starRng = new Random(777);
        private readonly float[] _starX = new float[220];
        private readonly float[] _starY = new float[220];
        private readonly float[] _starSize = new float[220];
        private readonly float[] _starPhase = new float[220];
        private readonly float[] _starFreq = new float[220];

        private float _currentHorizon = GH * 0.45f;
        private double _lastTime;

        public CloudSky()
        {
            InitStars();
        }

        private void InitStars()
        {
            for (int i = 0; i < _starX.Length; i++)
            {
                _starX[i] = (float)_starRng.NextDouble();
                _starY[i] = (float)_starRng.NextDouble() * 0.72f;
                _starSize[i] = 0.6f + (float)_starRng.NextDouble() * 1.4f;
                _starPhase[i] = (float)(_starRng.NextDouble() * Math.PI * 2.0);
                _starFreq[i] = 1.5f + (float)_starRng.NextDouble() * 3.5f;
            }
        }

        public void Update(WriteableBitmap bmp, double timeSeconds)
        {
            _lastTime = timeSeconds;

            // 1) Захват уменьшенного кадра экрана для оценки горизонта
            bool captured = ScreenSampler.CaptureDownscaled(GW, GH, _frameRgb);

            if (captured && Settings.SkyAuto)
                DetectHorizonSmooth();
            else if (Settings.SkyAuto)
                _currentHorizon += ((GH * 0.42f) - _currentHorizon) * 0.08f;
            else
            {
                float target = (float)(GH * Math.Clamp(Settings.SkyHeightPercent, 0.12, 0.92));
                _currentHorizon += (target - _currentHorizon) * 0.12f;
            }

            BuildColumnAlpha();
            Render(bmp);
        }

        // ================= ОПРЕДЕЛЕНИЕ ГОРИЗОНТА =================
        private void DetectHorizonSmooth()
        {
            // Эталонный цвет неба — медиана верхних строк
            float refR = 0, refG = 0, refB = 0;
            int cnt = 0;

            for (int x = 0; x < GW; x++)
            {
                for (int y = 0; y < 3; y++)
                {
                    int idx = (y * GW + x) * 3;
                    refR += _frameRgb[idx];
                    refG += _frameRgb[idx + 1];
                    refB += _frameRgb[idx + 2];
                    cnt++;
                }
            }

            if (cnt > 0)
            {
                refR /= cnt;
                refG /= cnt;
                refB /= cnt;
            }

            // По каждой колонке ищем первую границу, где пиксель перестаёт походить на верхнее небо
            for (int x = 0; x < GW; x++)
            {
                float topR = 0, topG = 0, topB = 0;
                int ts = 0;

                for (int y = 0; y < 2; y++)
                {
                    int idx = (y * GW + x) * 3;
                    topR += _frameRgb[idx];
                    topG += _frameRgb[idx + 1];
                    topB += _frameRgb[idx + 2];
                    ts++;
                }

                if (ts > 0)
                {
                    topR /= ts;
                    topG /= ts;
                    topB /= ts;
                }
                else
                {
                    topR = refR;
                    topG = refG;
                    topB = refB;
                }

                int maxY = (int)(GH * 0.64);
                int h = maxY;

                for (int y = 2; y < maxY; y++)
                {
                    int idx = (y * GW + x) * 3;
                    float r = _frameRgb[idx];
                    float g = _frameRgb[idx + 1];
                    float b = _frameRgb[idx + 2];

                    float dev = Math.Abs(r - topR) + Math.Abs(g - topG) + Math.Abs(b - topB);
                    float lum = 0.299f * r + 0.587f * g + 0.114f * b;

                    // Резкий перепад яркости или цвета = край здания/горы/песка
                    if (dev > 68f || lum < 34f)
                    {
                        h = y;
                        break;
                    }
                }

                _horizon[x] = h;
            }

            // Сильное горизонтальное сглаживание (box blur x3), чтобы полностью убрать скачки и «квадратность»
            Array.Copy(_horizon, _horizonTmp, GW);

            for (int pass = 0; pass < 3; pass++)
            {
                int radius = pass == 0 ? 14 : 10;

                for (int x = 0; x < GW; x++)
                {
                    float sum = 0;
                    int c = 0;

                    for (int dx = -radius; dx <= radius; dx++)
                    {
                        int xx = x + dx;
                        if (xx < 0) xx = 0;
                        if (xx >= GW) xx = GW - 1;
                        sum += _horizonTmp[xx];
                        c++;
                    }

                    _horizonSmooth[x] = sum / c;
                }

                Array.Copy(_horizonSmooth, _horizonTmp, GW);
            }

            // Плавно подтягиваем текущий горизонт по центру (устойчивость к тряске)
            float centerAvg = 0;
            int cc = 0;
            for (int x = GW / 3; x < GW * 2 / 3; x++)
            {
                centerAvg += _horizonSmooth[x];
                cc++;
            }

            if (cc > 0)
            {
                centerAvg /= cc;
                _currentHorizon += (centerAvg - _currentHorizon) * 0.16f;
            }
        }

        // ================= МЯГКАЯ МАСКА =================
        private void BuildColumnAlpha()
        {
            Array.Clear(_columnAlpha, 0, _columnAlpha.Length);

            float maxAllowed = GH * 0.68f;
            float globalHorizon = Math.Clamp(_currentHorizon, 6f, maxAllowed);

            for (int x = 0; x < GW; x++)
            {
                float hLocal = Settings.SkyAuto
                    ? Math.Clamp(_horizonSmooth[x], 4f, maxAllowed)
                    : (float)(GH * Math.Clamp(Settings.SkyHeightPercent, 0.12, 0.92));

                // Смешиваем локальный горизонт с общим — плавность и никаких дыр
                float h = hLocal * 0.7f + globalHorizon * 0.3f;

                // Плавное затухание по вертикали: 100% небо -> мягкий переход -> 0%
                float fadeLen = Math.Max(10f, h * 0.38f);

                for (int y = 0; y < GH; y++)
                {
                    float a;
                    if (y < h - fadeLen)
                    {
                        a = 1f;
                    }
                    else if (y < h + 2f)
                    {
                        float t = 1f - (y - (h - fadeLen)) / (fadeLen + 2f);
                        t = Math.Clamp(t, 0f, 1f);
                        a = t * t * (3f - 2f * t);
                    }
                    else
                    {
                        a = 0f;
                    }

                    _columnAlpha[y * GW + x] = a;
                }
            }

            // 2D-размытие маски (2 прохода), чтобы полностью исключить прямоугольные границы
            var tmp = new float[GW * GH];
            Array.Copy(_columnAlpha, tmp, _columnAlpha.Length);

            for (int pass = 0; pass < 2; pass++)
            {
                for (int y = 0; y < GH; y++)
                {
                    for (int x = 0; x < GW; x++)
                    {
                        float sum = 0, wsum = 0;

                        for (int dy = -2; dy <= 2; dy++)
                        {
                            int yy = y + dy;
                            if (yy < 0 || yy >= GH) continue;

                            for (int dx = -2; dx <= 2; dx++)
                            {
                                int xx = x + dx;
                                if (xx < 0 || xx >= GW) continue;

                                float w = 1f / (1f + Math.Abs(dx) + Math.Abs(dy));
                                sum += tmp[yy * GW + xx] * w;
                                wsum += w;
                            }
                        }

                        _columnAlpha[y * GW + x] = wsum > 0 ? sum / wsum : 0;
                    }
                }

                Array.Copy(_columnAlpha, tmp, _columnAlpha.Length);
            }
        }

        // ================= РЕНДЕР =================
        private static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFF) / 65535f;
            }
        }

        private static float Noise(float x, float y, int seed)
        {
            int xi = (int)Math.Floor(x);
            int yi = (int)Math.Floor(y);
            float xf = x - xi;
            float yf = y - yi;

            float u = xf * xf * (3f - 2f * xf);
            float v = yf * yf * (3f - 2f * yf);

            float a = Hash(xi, yi, seed);
            float b = Hash(xi + 1, yi, seed);
            float c = Hash(xi, yi + 1, seed);
            float d = Hash(xi + 1, yi + 1, seed);

            return (a * (1f - u) + b * u) * (1f - v) + (c * (1f - u) + d * u) * v;
        }

        private static float Fbm(float x, float y, int seed)
        {
            float val = 0f;
            float amp = 0.5f;
            float freq = 1f;
            for (int i = 0; i < 4; i++)
            {
                val += amp * Noise(x * freq, y * freq, seed + i * 17);
                amp *= 0.5f;
                freq *= 2.0f;
            }
            return val;
        }

        private static Color Lerp(Color a, Color b, float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            return Color.FromRgb(
                (byte)(a.R + (b.R - a.R) * t),
                (byte)(a.G + (b.G - a.G) * t),
                (byte)(a.B + (b.B - a.B) * t));
        }

        private void Render(WriteableBitmap bmp)
        {
            Color top, horizonCol, cloudCol, glowCol;
            float cloudThreshold;
            float baseOpacity;
            int seed;
            bool starsAllowed;

            switch (Settings.SkyPreset)
            {
                case 0: // Cosmo Night
                    top = Color.FromRgb(8, 10, 32);
                    horizonCol = Color.FromRgb(68, 42, 128);
                    cloudCol = Color.FromRgb(128, 96, 220);
                    glowCol = Color.FromRgb(170, 90, 255);
                    cloudThreshold = 0.52f;
                    baseOpacity = 0.82f;
                    seed = 11;
                    starsAllowed = true;
                    break;

                case 1: // Lava
                    top = Color.FromRgb(24, 4, 6);
                    horizonCol = Color.FromRgb(170, 36, 18);
                    cloudCol = Color.FromRgb(255, 96, 40);
                    glowCol = Color.FromRgb(255, 170, 60);
                    cloudThreshold = 0.50f;
                    baseOpacity = 0.84f;
                    seed = 23;
                    starsAllowed = false;
                    break;

                case 2: // Purple
                    top = Color.FromRgb(22, 6, 48);
                    horizonCol = Color.FromRgb(105, 30, 175);
                    cloudCol = Color.FromRgb(180, 90, 255);
                    glowCol = Color.FromRgb(225, 130, 255);
                    cloudThreshold = 0.50f;
                    baseOpacity = 0.84f;
                    seed = 37;
                    starsAllowed = true;
                    break;

                default: // Clear Blue
                    top = Color.FromRgb(38, 128, 210);
                    horizonCol = Color.FromRgb(165, 220, 250);
                    cloudCol = Color.FromRgb(255, 255, 255);
                    glowCol = Color.FromRgb(255, 240, 200);
                    cloudThreshold = 0.55f;
                    baseOpacity = 0.62f;
                    seed = 51;
                    starsAllowed = false;
                    break;
            }

            float opacity = baseOpacity * (float)Math.Clamp(Settings.SkyOpacity / 0.74, 0.25, 1.2);
            opacity = Math.Clamp(opacity, 0.08f, 0.95f);

            float density = (float)Math.Clamp(Settings.SkyCloudDensity, 0.1, 1.0);
            float parallax = (float)Math.Clamp(Settings.SkyParallax, 0.0, 1.0);
            double time = _lastTime;

            float driftX = (float)(time * 0.012 * (0.3 + parallax));
            float driftY = (float)(time * 0.004 * (0.2 + parallax));

            for (int y = 0; y < GH; y++)
            {
                float v = y / (float)(GH - 1);

                for (int x = 0; x < GW; x++)
                {
                    int mIdx = y * GW + x;
                    float m = _columnAlpha[mIdx];
                    int pIdx = mIdx * 4;

                    if (m <= 0.01f)
                    {
                        _pixels[pIdx + 0] = 0;
                        _pixels[pIdx + 1] = 0;
                        _pixels[pIdx + 2] = 0;
                        _pixels[pIdx + 3] = 0;
                        continue;
                    }

                    // Градиент
                    Color col = Lerp(top, horizonCol, v * v * (3f - 2f * v));

                    // Мягкое неоновое свечение у горизонта
                    float glowBand = (float)Math.Exp(-Math.Pow((v - 0.68) / 0.22, 2.0));
                    col = Lerp(col, glowCol, glowBand * 0.28f * (1f - v * 0.4f));

                    // Облака
                    float cloudFactor = 0f;
                    if (Settings.SkyCloudsEnabled)
                    {
                        float nx = x * 0.055f + driftX + v * parallax * 0.15f;
                        float ny = y * 0.085f + driftY;
                        float n = Fbm(nx, ny, seed);
                        float th = cloudThreshold + (1f - density) * 0.22f;
                        cloudFactor = Math.Clamp((n - th) / 0.24f, 0f, 1f);
                        cloudFactor = cloudFactor * cloudFactor * (3f - 2f * cloudFactor);
                        col = Lerp(col, cloudCol, cloudFactor * 0.62f);
                    }

                    // Звёзды
                    float star = 0f;
                    if (starsAllowed && Settings.SkyStarsEnabled && y < GH * 0.55)
                    {
                        for (int s = 0; s < _starX.Length; s++)
                        {
                            float sx = _starX[s] * GW;
                            float sy = _starY[s] * GH;

                            float dx = x - sx;
                            float dy = y - sy;
                            if (Math.Abs(dx) > 2.5f || Math.Abs(dy) > 2.5f) continue;

                            float dist = dx * dx + dy * dy;
                            float size = _starSize[s];
                            float core = (float)Math.Exp(-dist / (size * size * 1.5f));
                            float twinkle = 0.65f + 0.35f * (float)Math.Sin(time * _starFreq[s] + _starPhase[s]);
                            star = Math.Max(star, core * twinkle);
                        }

                        if (star > 0.01f)
                            col = Lerp(col, Colors.White, Math.Clamp(star * 0.9f, 0f, 1f));
                    }

                    // Ночная маска (лёгкий холодный тинт)
                    if (Settings.NightMaskEnabled && Settings.SkyPreset != 3)
                    {
                        col = Color.FromRgb(
                            (byte)Math.Clamp(col.R * 0.92f, 0, 255),
                            (byte)Math.Clamp(col.G * 0.94f, 0, 255),
                            (byte)Math.Clamp(col.B * 1.06f, 0, 255));
                    }

                    float alpha = m * opacity * (0.85f + 0.15f * cloudFactor);
                    int A = (int)Math.Clamp(alpha * 255f, 0, 255);

                    _pixels[pIdx + 0] = (byte)(col.B * A / 255);
                    _pixels[pIdx + 1] = (byte)(col.G * A / 255);
                    _pixels[pIdx + 2] = (byte)(col.R * A / 255);
                    _pixels[pIdx + 3] = (byte)A;
                }
            }

            bmp.WritePixels(new Int32Rect(0, 0, GW, GH), _pixels, GW * 4, 0);
        }
    }
}
