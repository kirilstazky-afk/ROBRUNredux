using System;
using System.Windows.Media;

namespace ROBRUNRedux
{
    public class CloudSky
    {
        public void Render(byte[] frameBuffer, byte[] maskBuffer, int width, int height,
            double elapsedSeconds, AppSettings settings, Color avgSkyColor)
        {
            Array.Clear(frameBuffer, 0, frameBuffer.Length);

            float opacity = (float)Math.Clamp(settings.SkyOpacity / 100.0, 0, 1);
            float density = (float)Math.Clamp(settings.CloudDensity / 100.0, 0, 1);
            float time = (float)(elapsedSeconds * (0.03 + settings.ParallaxSpeed / 400.0));

            Color sky = settings.SkyPreset == 1 ? Color.FromRgb(110, 25, 15)
                      : settings.SkyPreset == 2 ? Color.FromRgb(65, 20, 120)
                      : Color.FromRgb(15, 30, 85);
            Color cloud = settings.SkyPreset == 1 ? Color.FromRgb(255, 140, 80)
                        : settings.SkyPreset == 2 ? Color.FromRgb(215, 150, 255)
                        : Color.FromRgb(170, 195, 255);

            int maxY = (int)(height * 0.45);
            for (int y = 0; y < maxY; y++)
            {
                float ny = (float)y / height;
                float fade = Math.Min(1f, (maxY - y) / (maxY * 0.45f));

                for (int x = 0; x < width; x++)
                {
                    int i = y * width + x;
                    float nx = (float)x / width;

                    float c = 0;
                    if (settings.EnableClouds)
                    {
                        float n = Noise(nx * 5 + time, ny * 9) * 0.6f
                                + Noise(nx * 11 + time * 1.7f, ny * 20) * 0.3f
                                + Noise(nx * 23 + time * 2.3f, ny * 40) * 0.1f;
                        c = Math.Clamp((n - (0.65f - density * 0.35f)) * 3.5f, 0, 1);
                    }

                    // где небо распознано, эффект полный, в остальных местах слабее
                    float strength = maskBuffer[i] > 0 ? 1f : 0.45f;
                    float a = Math.Clamp(opacity * (0.45f + c * 0.45f), 0, 0.85f) * fade * strength;

                    int star = unchecked(x * 73856093 ^ y * 19349663) & 1023;
                    bool isStar = settings.EnableStars && star < 4 && c < 0.2f;

                    float r = sky.R + (cloud.R - sky.R) * c;
                    float g = sky.G + (cloud.G - sky.G) * c;
                    float b = sky.B + (cloud.B - sky.B) * c;
                    if (isStar)
                    {
                        r = g = b = 255;
                        a = opacity * fade * strength * (0.7f + 0.3f * (float)Math.Sin(elapsedSeconds * 3 + star + x));
                    }

                    // формат Pbgra32: цвет умножен на прозрачность
                    int p = i * 4;
                    frameBuffer[p] = (byte)(b * a);
                    frameBuffer[p + 1] = (byte)(g * a);
                    frameBuffer[p + 2] = (byte)(r * a);
                    frameBuffer[p + 3] = (byte)(a * 255);
                }
            }
        }

        private static float Noise(float x, float y)
        {
            int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y);
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3 - 2 * fx);
            fy = fy * fy * (3 - 2 * fy);
            float top = Hash(ix, iy) + (Hash(ix + 1, iy) - Hash(ix, iy)) * fx;
            float bottom = Hash(ix, iy + 1) + (Hash(ix + 1, iy + 1) - Hash(ix, iy + 1)) * fx;
            return top + (bottom - top) * fy;
        }

        private static float Hash(int x, int y)
        {
            unchecked
            {
                int n = x * 374761393 + y * 668265263;
                n = (n ^ (n >> 13)) * 1274126177;
                return (n & 0x7fffffff) / (float)int.MaxValue;
            }
        }
    }
}
