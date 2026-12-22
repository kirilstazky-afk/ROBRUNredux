using System;
using System.Windows.Media;

namespace ROBRUNRedux
{
    public class CloudSky
    {
        private readonly Random _rng = new Random(42);
        private readonly float[] _starX;
        private readonly float[] _starY;
        private readonly float[] _starBright;

        public CloudSky()
        {
            const int starCount = 180;
            _starX = new float[starCount];
            _starY = new float[starCount];
            _starBright = new float[starCount];

            for (int i = 0; i < starCount; i++)
            {
                _starX[i] = (float)_rng.NextDouble();
                _starY[i] = (float)(_rng.NextDouble() * 0.55);
                _starBright[i] = 0.3f + (float)_rng.NextDouble() * 0.7f;
            }
        }

        public void Render(byte[] frameBuffer, byte[] maskBuffer, int width, int height,
            double elapsedSeconds, AppSettings settings, Color avgSkyColor)
        {
            if (frameBuffer == null || maskBuffer == null) return;

            Array.Clear(frameBuffer, 0, frameBuffer.Length);

            float opacity = (float)Math.Clamp(settings.SkyOpacity / 100.0, 0.0, 1.0);
            if (opacity < 0.01f) return;

            int preset = settings.SkyPreset;
            byte baseR, baseG, baseB;

            if (preset == 1) // Lava
            {
                baseR = 90; baseG = 25; baseB = 10;
            }
            else if (preset == 2) // Purple
            {
                baseR = 40; baseG = 15; baseB = 80;
            }
            else // Cosmo Night
            {
                baseR = 12; baseG = 22; baseB = 55;
            }

            // Подмешиваем средний цвет неба
            baseR = (byte)((baseR * 3 + avgSkyColor.R) / 4);
            baseG = (byte)((baseG * 3 + avgSkyColor.G) / 4);
            baseB = (byte)((baseB * 3 + avgSkyColor.B) / 4);

            float cloudDensity = (float)Math.Clamp(settings.CloudDensity / 100.0, 0.0, 1.0);
            float parallax = (float)(settings.ParallaxSpeed / 100.0) * 0.15f;
            float time = (float)elapsedSeconds;

            bool enableClouds = settings.EnableClouds;
            bool enableStars = settings.EnableStars;

            int skyMaxY = (int)(height * Math.Clamp(settings.SkyMaxScreenRatio, 0.3, 0.85));

            for (int y = 0; y < height; y++)
            {
                if (y > skyMaxY) break;

                float ny = (float)y / height;
                float fade = 1f - ny * 1.4f;
                if (fade < 0) fade = 0;

                for (int x = 0; x < width; x++)
                {
                    int mi = y * width + x;
                    byte mask = mi < maskBuffer.Length ? maskBuffer[mi] : (byte)0;
                    if (mask < 8) continue;

                    float maskF = mask / 255f;
                    float a = opacity * fade * maskF;
                    if (a < 0.01f) continue;

                    float nx = (float)x / width;

                    // Базовый цвет неба с градиентом
                    float grad = 1f - ny * 0.6f;
                    byte r = (byte)(baseR * grad);
                    byte g = (byte)(baseG * grad);
                    byte b = (byte)(baseB * grad);

                    // Простые облака (value noise-ish)
                    if (enableClouds && cloudDensity > 0.05f)
                    {
                        float cx = nx * 4f + time * parallax;
                        float cy = ny * 3f + time * parallax * 0.3f;
                        float n = Noise(cx, cy) * 0.6f + Noise(cx * 2.1f, cy * 2.1f) * 0.4f;
                        n = (n - 0.35f) * cloudDensity * 2.2f;
                        if (n > 0)
                        {
                            float cloud = Math.Clamp(n, 0, 1) * 0.55f * fade;
                            r = (byte)Math.Clamp(r + cloud * 40, 0, 255);
                            g = (byte)Math.Clamp(g + cloud * 45, 0, 255);
                            b = (byte)Math.Clamp(b + cloud * 55, 0, 255);
                            a = Math.Clamp(a + cloud * 0.25f, 0, 1);
                        }
                    }

                    int pi = mi * 4;
                    if (pi + 3 >= frameBuffer.Length) continue;

                    byte alpha = (byte)(a * 255);
                    // Premultiplied BGRA
                    frameBuffer[pi] = (byte)(b * a);
                    frameBuffer[pi + 1] = (byte)(g * a);
                    frameBuffer[pi + 2] = (byte)(r * a);
                    frameBuffer[pi + 3] = alpha;
                }
            }

            // Звёзды
            if (enableStars)
            {
                int starCount = _starX.Length;
                for (int i = 0; i < starCount; i++)
                {
                    int sx = (int)(_starX[i] * width);
                    int sy = (int)(_starY[i] * height);
                    if (sy >= skyMaxY) continue;

                    int mi = sy * width + sx;
                    if (mi >= maskBuffer.Length || maskBuffer[mi] < 30) continue;

                    float twinkle = 0.6f + 0.4f * (float)Math.Sin(time * 2.5 + i);
                    float bright = _starBright[i] * twinkle * opacity;
                    byte sa = (byte)(bright * 220);

                    int pi = mi * 4;
                    if (pi + 3 >= frameBuffer.Length) continue;

                    frameBuffer[pi] = (byte)Math.Min(255, frameBuffer[pi] + sa);
                    frameBuffer[pi + 1] = (byte)Math.Min(255, frameBuffer[pi + 1] + sa);
                    frameBuffer[pi + 2] = (byte)Math.Min(255, frameBuffer[pi + 2] + sa);
                    frameBuffer[pi + 3] = (byte)Math.Min(255, frameBuffer[pi + 3] + sa / 2);
                }
            }
        }

        private static float Noise(float x, float y)
        {
            // Простой hash-noise
            int ix = (int)Math.Floor(x);
            int iy = (int)Math.Floor(y);
            float fx = x - ix;
            float fy = y - iy;

            float a = Hash(ix, iy);
            float b = Hash(ix + 1, iy);
            float c = Hash(ix, iy + 1);
            float d = Hash(ix + 1, iy + 1);

            float ux = fx * fx * (3 - 2 * fx);
            float uy = fy * fy * (3 - 2 * fy);

            return Lerp(Lerp(a, b, ux), Lerp(c, d, ux), uy);
        }

        private static float Hash(int x, int y)
        {
            int n = x * 374761393 + y * 668265263;
            n = (n ^ (n >> 13)) * 1274126177;
            return (n & 0x7fffffff) / (float)0x7fffffff;
        }

        private static float Lerp(float a, float b, float t) => a + (b - a) * t;
    }
}
