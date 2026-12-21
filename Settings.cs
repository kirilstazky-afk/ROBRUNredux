using System;
using System.Windows.Media;

namespace ROBRUNRedux
{
    public static class Settings
    {
        public static event Action Changed;
        public static void Notify() => Changed?.Invoke();

        // ---- Crosshair ----
        public static bool CrosshairEnabled { get; set; } = true;
        public static int CrosshairStyle { get; set; } = 1; // 0=Dot 1=Cross 2=Cross+Dot 3=Circle
        public static double CrosshairSize { get; set; } = 12;
        public static double CrosshairThickness { get; set; } = 2;
        public static double CrosshairGap { get; set; } = 4;
        public static double CrosshairOpacity { get; set; } = 1.0;
        public static Color CrosshairColor { get; set; } = Color.FromRgb(0, 255, 100);
        public static bool CrosshairOutline { get; set; } = true;

        // ---- Sky gradient ----
        public static bool SkyEnabled { get; set; } = false;
        public static bool SkyAuto { get; set; } = true;
        public static Color SkyColor { get; set; } = Color.FromRgb(139, 0, 255);
        public static double SkyOpacity { get; set; } = 0.35;
        public static double SkyHeightPercent { get; set; } = 0.35;

        // ---- Gamma ----
        public static double GammaBrightness { get; set; } = 1.0;
        public static double GammaContrast   { get; set; } = 1.0;
        public static double GammaR          { get; set; } = 1.0;
        public static double GammaG          { get; set; } = 1.0;
        public static double GammaB          { get; set; } = 1.0;
    }
}
