using System;
using System.Runtime.InteropServices;

namespace ROBRUNRedux
{
    public static class GammaRamp
    {
        [DllImport("gdi32.dll")]
        private static extern bool SetDeviceGammaRamp(IntPtr hDC, ref RAMP lpRamp);

        [DllImport("user32.dll")]
        private static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [StructLayout(LayoutKind.Sequential)]
        private struct RAMP
        {
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 256)]
            public ushort[] Red;

            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 256)]
            public ushort[] Green;

            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 256)]
            public ushort[] Blue;
        }

        public static void ApplyFromSettings()
        {
            var ramp = BuildRamp(
                Settings.GammaBrightness,
                Settings.GammaContrast,
                Settings.GammaR,
                Settings.GammaG,
                Settings.GammaB);
            Apply(ramp);
        }

        public static void Reset()
        {
            var ramp = BuildRamp(1.0, 1.0, 1.0, 1.0, 1.0);
            Apply(ramp);
        }

        private static void Apply(RAMP ramp)
        {
            IntPtr hdc = GetDC(IntPtr.Zero);
            try
            {
                SetDeviceGammaRamp(hdc, ref ramp);
            }
            finally
            {
                ReleaseDC(IntPtr.Zero, hdc);
            }
        }

        private static RAMP BuildRamp(double brightness, double contrast, double r, double g, double b)
        {
            var ramp = new RAMP
            {
                Red = new ushort[256],
                Green = new ushort[256],
                Blue = new ushort[256]
            };

            for (int i = 0; i < 256; i++)
            {
                double v = i / 255.0;
                v = (v - 0.5) * contrast + 0.5 + (brightness - 1.0);
                v = Math.Clamp(v, 0.0, 1.0);

                ramp.Red[i] = (ushort)Math.Clamp((v * r) * 65535.0, 0, 65535);
                ramp.Green[i] = (ushort)Math.Clamp((v * g) * 65535.0, 0, 65535);
                ramp.Blue[i] = (ushort)Math.Clamp((v * b) * 65535.0, 0, 65535);
            }

            return ramp;
        }
    }
}
