using System;
using System.Drawing;
using System.Windows.Media;

namespace ROBRUNRedux
{
    public static class ScreenSampler
    {
        public static Color GetPixelAt(int x, int y)
        {
            try
            {
                using var bmp = new Bitmap(1, 1);
                using var g = Graphics.FromImage(bmp);
                g.CopyFromScreen(x, y, 0, 0, new System.Drawing.Size(1, 1));
                var c = bmp.GetPixel(0, 0);
                return Color.FromRgb(c.R, c.G, c.B);
            }
            catch { return Colors.Black; }
        }
    }
}
