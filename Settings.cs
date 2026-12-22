namespace ROBRUNRedux
{
    public class AppSettings
    {
        public bool EnableCustomSky { get; set; } = true;
        public double CloudDensity { get; set; } = 45;
        public double ParallaxSpeed { get; set; } = 25;
        public double GammaBrightness { get; set; } = 0.88; // 0.70..1.00
        public double BlueShift { get; set; } = 8;           // 0..30
        public int OverlayFps { get; set; } = 30;            // 15..60
        public bool DuckExternalAudio { get; set; } = false;
        public double SkyMaxScreenRatio { get; set; } = 0.55; // макс. верхняя зона экрана
    }
}
