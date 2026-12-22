using System;
using System.Windows.Media;

namespace ROBRUNRedux
{
    public static class Settings
    {
        public static bool CrosshairEnabled = true, CrosshairOutline = true;
        public static double CrosshairSize = 12, CrosshairThickness = 2, CrosshairGap = 6, CrosshairOpacity = 1;
        public static int CrosshairStyle = 1;
        public static Color CrosshairColor = Color.FromRgb(0, 255, 100);

        public static bool SkyEnabled = false, SkyAuto = true;
        public static double SkyOpacity = 0.7, SkyHeightPercent = 0.75;
        public static int SkyPreset = -1;
        public static Color SkyColor = Color.FromRgb(75, 0, 130);

        public static double GammaBrightness = 1, GammaContrast = 1, GammaR = 1, GammaG = 1, GammaB = 1;
        public static bool SoundReduxEnabled, FpsBoostEnabled;

        public static event Action Changed;
        public static void Notify() => Changed?.Invoke();
    }
}
