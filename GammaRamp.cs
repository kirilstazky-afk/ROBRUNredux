using System;
using System.Runtime.InteropServices;

namespace ROBRUNRedux
{
    public static class GammaRamp
    {
        [DllImport("gdi32.dll")]
        private static extern bool SetDeviceGammaRamp(IntPtr hDC, ref RAMP lpRamp);

        [DllImport("gdi32.dll")]
        private static extern bool GetDeviceGammaRamp(IntPtr hDC, ref RAMP lpRamp);

        [DllImport("user32.dll")]
        private static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
        private struct RAMP
        {
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 256)]
            public ushort[] Red;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 256)]
            public ushort[] Green;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 256)]
            public ushort[] Blue;
        }

        private static RAMP? _original;
        private static bool _applied;

        public static void ApplySoftNight(double brightnessPercent, double blueShiftPercent)
        {
            try
            {
                IntPtr hdc = GetDC(IntPtr.Zero);
                if (hdc == IntPtr.Zero) return;

                if (!_applied)
                {
                    var orig = new RAMP
                    {
                        Red = new ushort[256],
                        Green = new ushort[256],
                        Blue = new ushort[256]
                    };
                    if (GetDeviceGammaRamp(hdc, ref orig))
                        _original = orig;
                }

                double brightness = Math.Clamp(brightnessPercent / 100.0, 0.5, 1.0);
                double blueShift = Math.Clamp(blueShiftPercent / 100.0, 0.0, 0.4);

                var ramp = new RAMP
                {
                    Red = new ushort[256],
                    Green = new ushort[256],
                    Blue = new ushort[256]
                };

                for (int i = 0; i < 256; i++)
                {
                    double v = i / 255.0;
                    // мягкая кривая
                    double curved = Math.Pow(v, 1.05) * brightness;

                    double r = curved * (1.0 - blueShift * 0.35);
                    double g = curved * (1.0 - blueShift * 0.15);
                    double b = Math.Min(1.0, curved * (1.0 + blueShift * 0.25));

                    ramp.Red[i] = (ushort)(Math.Clamp(r, 0, 1) * 65535);
                    ramp.Green[i] = (ushort)(Math.Clamp(g, 0, 1) * 65535);
                    ramp.Blue[i] = (ushort)(Math.Clamp(b, 0, 1) * 65535);
                }

                SetDeviceGammaRamp(hdc, ref ramp);
                _applied = true;
                ReleaseDC(IntPtr.Zero, hdc);
            }
            catch { }
        }

        public static void Restore()
        {
            if (!_applied || _original == null) return;

            try
            {
                IntPtr hdc = GetDC(IntPtr.Zero);
                if (hdc == IntPtr.Zero) return;

                var orig = _original.Value;
                SetDeviceGammaRamp(hdc, ref orig);
                ReleaseDC(IntPtr.Zero, hdc);
            }
            catch { }

            _applied = false;
        }
    }
}
