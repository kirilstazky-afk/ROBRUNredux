using System;
using System.Runtime.InteropServices;

namespace ROBRUNRedux
{
    public static class GammaRamp
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct RAMP
        {
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 256)]
            public ushort[] Red;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 256)]
            public ushort[] Green;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 256)]
            public ushort[] Blue;
        }

        [DllImport("gdi32.dll", SetLastError = true)]
        private static extern bool SetDeviceGammaRamp(IntPtr hDC, ref RAMP lpRamp);

        [DllImport("gdi32.dll", SetLastError = true)]
        private static extern bool GetDeviceGammaRamp(IntPtr hDC, ref RAMP lpRamp);

        [DllImport("user32.dll")]
        private static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        private static RAMP _original;
        private static bool _hasOriginal;

        public static void CaptureOriginal()
        {
            try
            {
                IntPtr hdc = GetDC(IntPtr.Zero);
                var ramp = new RAMP
                {
                    Red = new ushort[256],
                    Green = new ushort[256],
                    Blue = new ushort[256]
                };
                if (GetDeviceGammaRamp(hdc, ref ramp))
                {
                    _original = ramp;
                    _hasOriginal = true;
                }
                ReleaseDC(IntPtr.Zero, hdc);
            }
            catch { /* ignore */ }
        }

        public static void Apply(double brightness, double contrast,
                                 double rMul, double gMul, double bMul)
        {
            try
            {
                IntPtr hdc = GetDC(IntPtr.Zero);

                var ramp = new RAMP
                {
                    Red = new ushort[256],
                    Green = new ushort[256],
                    Blue = new ushort[256]
                };

                for (int i = 0; i < 256; i++)
                {
                    double v = i / 255.0;
                    v = (v - 0.5) * contrast + 0.5;
                    v = v * brightness;
                    if (v < 0.0) v = 0.0;
                    if (v > 1.0) v = 1.0;

                    double rr = v * rMul; if (rr < 0.0) rr = 0.0; if (rr > 1.0) rr = 1.0;
                    double gg = v * gMul; if (gg < 0.0) gg = 0.0; if (gg > 1.0) gg = 1.0;
                    double bb = v * bMul; if (bb < 0.0) bb = 0.0; if (bb > 1.0) bb = 1.0;

                    ramp.Red[i]   = (ushort)(rr * 65535.0);
                    ramp.Green[i] = (ushort)(gg * 65535.0);
                    ramp.Blue[i]  = (ushort)(bb * 65535.0);
                }

                SetDeviceGammaRamp(hdc, ref ramp);
                ReleaseDC(IntPtr.Zero, hdc);
            }
            catch { /* ignore */ }
        }

        public static void ApplyFromSettings()
        {
            Apply(Settings.GammaBrightness, Settings.GammaContrast,
                  Settings.GammaR, Settings.GammaG, Settings.GammaB);
        }

        public static void Reset()
        {
            try
            {
                IntPtr hdc = GetDC(IntPtr.Zero);
                if (_hasOriginal)
                {
                    SetDeviceGammaRamp(hdc, ref _original);
                }
                else
                {
                    var ramp = new RAMP
                    {
                        Red = new ushort[256],
                        Green = new ushort[256],
                        Blue = new ushort[256]
                    };
                    for (int i = 0; i < 256; i++)
                    {
                        ushort v = (ushort)(i * 257);
                        ramp.Red[i] = v;
                        ramp.Green[i] = v;
                        ramp.Blue[i] = v;
                    }
                    SetDeviceGammaRamp(hdc, ref ramp);
                }
                ReleaseDC(IntPtr.Zero, hdc);
            }
            catch { /* ignore */ }
        }
    }
}
