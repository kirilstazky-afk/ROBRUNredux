using System;
using System.Windows.Media;

namespace ROBRUNRedux
{
    public static class Settings
    {
        public static event Action Changed;
        public static void Notify() => Changed?.Invoke();

        // Прицел
        public static bool CrosshairEnabled { get; set; } = false;
        public static int CrosshairStyle { get; set; } = 1;
        public static double CrosshairSize { get; set; } = 12;
        public static double CrosshairThickness { get; set; } = 2;
        public static double CrosshairGap { get; set; } = 6;
        public static double CrosshairOpacity { get; set; } = 1.0;
        public static bool CrosshairOutline { get; set; } = true;
        public static Color CrosshairColor { get; set; } = Color.FromRgb(0, 255, 100);

        // Небо
        public static bool SkyEnabled { get; set; } = false;
        public static bool SkyAuto { get; set; } = true;
        public static double SkyOpacity { get; set; } = 0.65;
        public static double SkyHeightPercent { get; set; } = 0.45;
        public static double SkyHeight { get; set; } = 0.45;
        public static Color SkyColor { get; set; } = Color.FromRgb(135, 206, 235);
        public static int SkyPreset { get; set; } = 2;

        // Гамма
        public static double GammaBrightness { get; set; } = 1.0;
        public static double GammaContrast { get; set; } = 1.0;
        public static double GammaR { get; set; } = 1.0;
        public static double GammaG { get; set; } = 1.0;
        public static double GammaB { get; set; } = 1.0;

        // Звук / буст / доп.
        public static bool FpsBoostEnabled { get; set; } = false;
        public static bool SoundReduxEnabled { get; set; } = false;
        public static double SoundVolume { get; set; } = 1.0;
        public static bool FullscreenEnabled { get; set; } = false;
        public static bool TracersEnabled { get; set; } = false;
        public static Color TracersColor { get; set; } = Color.FromRgb(255, 60, 60);
        public static double TracersWidth { get; set; } = 2.0;
        public static double TracersLength { get; set; } = 100.0;
    }
}
