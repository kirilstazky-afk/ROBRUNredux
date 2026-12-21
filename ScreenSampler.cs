using System;
using System.Runtime.InteropServices;
using System.Windows.Media;

namespace ROBRUNRedux
{
    public static class ScreenSampler
    {
        [DllImport("user32.dll")]
        private static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("gdi32.dll")]
        private static extern uint GetPixel(IntPtr hdc, int x, int y);

        public static Color GetPixelAt(int x, int y)
        {
            try
            {
                IntPtr hdc = GetDC(IntPtr.Zero);
                uint pixel = GetPixel(hdc, x, y);
                ReleaseDC(IntPtr.Zero, hdc);

                byte r = (byte)(pixel & 0xFF);
                byte g = (byte)((pixel >> 8) & 0xFF);
                byte b = (byte)((pixel >> 16) & 0xFF);
                return Color.FromRgb(r, g, b);
            }
            catch
            {
                return Colors.Black;
            }
        }
    }
}
