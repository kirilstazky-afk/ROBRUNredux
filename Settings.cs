using System;
using System.IO;
using System.Text.Json;
using System.Windows.Media;

namespace ROBRUNRedux
{
    public static class Settings
    {
        public static event Action Changed;
        public static void Notify() => Changed?.Invoke();

        // --- Overlay ---
        public static bool OverlayEnabled { get; set; } = true;

        // --- Crosshair ---
        public static bool CrosshairEnabled { get; set; } = false;
        public static int CrosshairStyle { get; set; } = 2; // 0 dot, 1 cross, 2 cross+dot, 3 circle
        public static double CrosshairSize { get; set; } = 12;
        public static double CrosshairThickness { get; set; } = 2;
        public static double CrosshairGap { get; set; } = 6;
        public static double CrosshairOpacity { get; set; } = 1.0;
        public static bool CrosshairOutline { get; set; } = true;
        public static Color CrosshairColor { get; set; } = Color.FromRgb(255, 70, 110);

        // --- Sky & Clouds ---
        public static bool SkyEnabled { get; set; } = false;
        public static bool SkyAuto { get; set; } = true;
        public static double SkyOpacity { get; set; } = 0.74;
        public static double SkyHeightPercent { get; set; } = 0.62;
        public static double SkyHeight { get; set; } = 0.62;
        public static Color SkyColor { get; set; } = Color.FromRgb(95, 65, 220);
        public static int SkyPreset { get; set; } = 0; // 0 Cosmo Night, 1 Lava, 2 Purple, 3 Clear Blue
        public static bool NightMaskEnabled { get; set; } = true;
        public static bool SkyCloudsEnabled { get; set; } = true;
        public static bool SkyStarsEnabled { get; set; } = true;
        public static double SkyCloudDensity { get; set; } = 0.80;
        public static double SkyParallax { get; set; } = 0.22;

        // --- Bullet Tracers ---
        public static bool TracersEnabled { get; set; } = false;
        public static Color TracersColor { get; set; } = Color.FromRgb(255, 80, 120);
        public static double TracersWidth { get; set; } = 2.0;
        public static double TracersLength { get; set; } = 90.0;
        public static double TracersDurationMs { get; set; } = 140.0;

        // --- Gamma ---
        public static double GammaBrightness { get; set; } = 1.0;
        public static double GammaContrast { get; set; } = 1.0;
        public static double GammaR { get; set; } = 1.0;
        public static double GammaG { get; set; } = 1.0;
        public static double GammaB { get; set; } = 1.0;

        // --- Performance / Audio / Fullscreen ---
        public static bool FpsBoostEnabled { get; set; } = false;
        public static bool SoundReduxEnabled { get; set; } = true;
        public static double SoundVolume { get; set; } = 1.0;
        public static bool FullscreenEnabled { get; set; } = false;

        // --- Сохранение/загрузка настроек ---
        private class Dto
        {
            public bool OverlayEnabled { get; set; }
            public bool CrosshairEnabled { get; set; }
            public int CrosshairStyle { get; set; }
            public double CrosshairSize { get; set; }
            public double CrosshairThickness { get; set; }
            public double CrosshairGap { get; set; }
            public double CrosshairOpacity { get; set; }
            public bool CrosshairOutline { get; set; }
            public string CrosshairColorHex { get; set; }

            public bool SkyEnabled { get; set; }
            public bool SkyAuto { get; set; }
            public double SkyOpacity { get; set; }
            public double SkyHeightPercent { get; set; }
            public int SkyPreset { get; set; }
            public bool NightMaskEnabled { get; set; }
            public bool SkyCloudsEnabled { get; set; }
            public bool SkyStarsEnabled { get; set; }
            public double SkyCloudDensity { get; set; }
            public double SkyParallax { get; set; }

            public bool TracersEnabled { get; set; }
            public string TracersColorHex { get; set; }
            public double TracersWidth { get; set; }
            public double TracersLength { get; set; }

            public double GammaBrightness { get; set; }
            public double GammaContrast { get; set; }
            public double GammaR { get; set; }
            public double GammaG { get; set; }
            public double GammaB { get; set; }

            public bool FpsBoostEnabled { get; set; }
            public bool SoundReduxEnabled { get; set; }
            public double SoundVolume { get; set; }
        }

        private static string SettingsPath => Path.Combine(AppContext.BaseDirectory, "settings.json");

        public static void Save()
        {
            try
            {
                var dto = new Dto
                {
                    OverlayEnabled = OverlayEnabled,
                    CrosshairEnabled = CrosshairEnabled,
                    CrosshairStyle = CrosshairStyle,
                    CrosshairSize = CrosshairSize,
                    CrosshairThickness = CrosshairThickness,
                    CrosshairGap = CrosshairGap,
                    CrosshairOpacity = CrosshairOpacity,
                    CrosshairOutline = CrosshairOutline,
                    CrosshairColorHex = ColorToHex(CrosshairColor),

                    SkyEnabled = SkyEnabled,
                    SkyAuto = SkyAuto,
                    SkyOpacity = SkyOpacity,
                    SkyHeightPercent = SkyHeightPercent,
                    SkyPreset = SkyPreset,
                    NightMaskEnabled = NightMaskEnabled,
                    SkyCloudsEnabled = SkyCloudsEnabled,
                    SkyStarsEnabled = SkyStarsEnabled,
                    SkyCloudDensity = SkyCloudDensity,
                    SkyParallax = SkyParallax,

                    TracersEnabled = TracersEnabled,
                    TracersColorHex = ColorToHex(TracersColor),
                    TracersWidth = TracersWidth,
                    TracersLength = TracersLength,

                    GammaBrightness = GammaBrightness,
                    GammaContrast = GammaContrast,
                    GammaR = GammaR,
                    GammaG = GammaG,
                    GammaB = GammaB,

                    FpsBoostEnabled = FpsBoostEnabled,
                    SoundReduxEnabled = SoundReduxEnabled,
                    SoundVolume = SoundVolume
                };

                string json = JsonSerializer.Serialize(dto, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(SettingsPath, json);
            }
            catch { }
        }

        public static void Load()
        {
            try
            {
                if (!File.Exists(SettingsPath)) return;

                string json = File.ReadAllText(SettingsPath);
                var dto = JsonSerializer.Deserialize<Dto>(json);
                if (dto == null) return;

                OverlayEnabled = dto.OverlayEnabled;
                CrosshairEnabled = dto.CrosshairEnabled;
                CrosshairStyle = dto.CrosshairStyle;
                CrosshairSize = dto.CrosshairSize;
                CrosshairThickness = dto.CrosshairThickness;
                CrosshairGap = dto.CrosshairGap;
                CrosshairOpacity = dto.CrosshairOpacity;
                CrosshairOutline = dto.CrosshairOutline;
                CrosshairColor = HexToColor(dto.CrosshairColorHex, CrosshairColor);

                SkyEnabled = dto.SkyEnabled;
                SkyAuto = dto.SkyAuto;
                SkyOpacity = dto.SkyOpacity;
                SkyHeightPercent = dto.SkyHeightPercent;
                SkyHeight = SkyHeightPercent;
                SkyPreset = dto.SkyPreset;
                NightMaskEnabled = dto.NightMaskEnabled;
                SkyCloudsEnabled = dto.SkyCloudsEnabled;
                SkyStarsEnabled = dto.SkyStarsEnabled;
                SkyCloudDensity = dto.SkyCloudDensity;
                SkyParallax = dto.SkyParallax;

                TracersEnabled = dto.TracersEnabled;
                TracersColor = HexToColor(dto.TracersColorHex, TracersColor);
                TracersWidth = dto.TracersWidth;
                TracersLength = dto.TracersLength;

                GammaBrightness = dto.GammaBrightness;
                GammaContrast = dto.GammaContrast;
                GammaR = dto.GammaR;
                GammaG = dto.GammaG;
                GammaB = dto.GammaB;

                FpsBoostEnabled = dto.FpsBoostEnabled;
                SoundReduxEnabled = dto.SoundReduxEnabled;
                SoundVolume = dto.SoundVolume;
            }
            catch { }
        }

        private static string ColorToHex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";

        private static Color HexToColor(string hex, Color fallback)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(hex)) return fallback;
                if (!hex.StartsWith("#")) hex = "#" + hex;
                return (Color)ColorConverter.ConvertFromString(hex);
            }
            catch { return fallback; }
        }
    }

    // Совместимость со старыми файлами, которые ссылаются на AppSettings
    public static class AppSettings
    {
        public static event Action Changed
        {
            add => Settings.Changed += value;
            remove => Settings.Changed -= value;
        }
        public static void Notify() => Settings.Notify();

        public static bool OverlayEnabled { get => Settings.OverlayEnabled; set => Settings.OverlayEnabled = value; }
        public static bool CrosshairEnabled { get => Settings.CrosshairEnabled; set => Settings.CrosshairEnabled = value; }
        public static int CrosshairStyle { get => Settings.CrosshairStyle; set => Settings.CrosshairStyle = value; }
        public static double CrosshairSize { get => Settings.CrosshairSize; set => Settings.CrosshairSize = value; }
        public static double CrosshairThickness { get => Settings.CrosshairThickness; set => Settings.CrosshairThickness = value; }
        public static double CrosshairGap { get => Settings.CrosshairGap; set => Settings.CrosshairGap = value; }
        public static double CrosshairOpacity { get => Settings.CrosshairOpacity; set => Settings.CrosshairOpacity = value; }
        public static bool CrosshairOutline { get => Settings.CrosshairOutline; set => Settings.CrosshairOutline = value; }
        public static Color CrosshairColor { get => Settings.CrosshairColor; set => Settings.CrosshairColor = value; }

        public static bool SkyEnabled { get => Settings.SkyEnabled; set => Settings.SkyEnabled = value; }
        public static bool SkyAuto { get => Settings.SkyAuto; set => Settings.SkyAuto = value; }
        public static double SkyOpacity { get => Settings.SkyOpacity; set => Settings.SkyOpacity = value; }
        public static double SkyHeightPercent { get => Settings.SkyHeightPercent; set => Settings.SkyHeightPercent = value; }
        public static double SkyHeight { get => Settings.SkyHeight; set => Settings.SkyHeight = value; }
        public static Color SkyColor { get => Settings.SkyColor; set => Settings.SkyColor = value; }
        public static int SkyPreset { get => Settings.SkyPreset; set => Settings.SkyPreset = value; }
        public static bool NightMaskEnabled { get => Settings.NightMaskEnabled; set => Settings.NightMaskEnabled = value; }
        public static bool SkyCloudsEnabled { get => Settings.SkyCloudsEnabled; set => Settings.SkyCloudsEnabled = value; }
        public static bool SkyStarsEnabled { get => Settings.SkyStarsEnabled; set => Settings.SkyStarsEnabled = value; }
        public static double SkyCloudDensity { get => Settings.SkyCloudDensity; set => Settings.SkyCloudDensity = value; }
        public static double SkyParallax { get => Settings.SkyParallax; set => Settings.SkyParallax = value; }

        public static bool TracersEnabled { get => Settings.TracersEnabled; set => Settings.TracersEnabled = value; }
        public static Color TracersColor { get => Settings.TracersColor; set => Settings.TracersColor = value; }
        public static double TracersWidth { get => Settings.TracersWidth; set => Settings.TracersWidth = value; }
        public static double TracersLength { get => Settings.TracersLength; set => Settings.TracersLength = value; }

        public static double GammaBrightness { get => Settings.GammaBrightness; set => Settings.GammaBrightness = value; }
        public static double GammaContrast { get => Settings.GammaContrast; set => Settings.GammaContrast = value; }
        public static double GammaR { get => Settings.GammaR; set => Settings.GammaR = value; }
        public static double GammaG { get => Settings.GammaG; set => Settings.GammaG = value; }
        public static double GammaB { get => Settings.GammaB; set => Settings.GammaB = value; }

        public static bool FpsBoostEnabled { get => Settings.FpsBoostEnabled; set => Settings.FpsBoostEnabled = value; }
        public static bool SoundReduxEnabled { get => Settings.SoundReduxEnabled; set => Settings.SoundReduxEnabled = value; }
        public static double SoundVolume { get => Settings.SoundVolume; set => Settings.SoundVolume = value; }
        public static bool FullscreenEnabled { get => Settings.FullscreenEnabled; set => Settings.FullscreenEnabled = value; }
    }
}
