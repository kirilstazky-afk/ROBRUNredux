using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace ROBRUNRedux
{
    public partial class SplashWindow : Window
    {
        public event EventHandler Completed;

        private const double Duration = 7.0;
        private const string LogoFileName = "file_00000000802482468db58ebf3a78cf59.png";
        private const string BgFileName = "IMG_57c705b0-6be7-4711-ab6e-d75dd5ee70fc.jpg";
        private const string AudioFileName = "splash_intro.mp3";

        // Точка удара в мировых координатах 1280x720 (крыша ангара справа-сверху)
        private const double RoofX = 770.0;
        private const double RoofY = 205.0;

        // Куда крыша приходит на экране после подлёта камеры
        private const double ImpactScreenX = 640.0;
        private const double ImpactScreenY = 320.0;

        private readonly Stopwatch _sw = new Stopwatch();
        private bool _running;
        private bool _completed;
        private bool _impactDone;

        private MediaPlayer _mediaPlayer;
        private readonly Random _rng = new Random(1337);

        private struct MuzzleEvent
        {
            public double Time;
            public double X;
            public double Y;
            public double Size;
            public double Angle;
        }

        private MuzzleEvent[] _muzzleEvents;

        public SplashWindow()
        {
            InitializeComponent();

            LoadAssets();
            BuildMuzzleSchedule();

            Loaded += OnLoaded;
            Closed += OnClosed;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            _running = true;
            _sw.Restart();

            try
            {
                CompositionTarget.Rendering += OnRendering;
            }
            catch { }

            PlayIntroAudio();
            ApplyFrame(0.0);
        }

        private void OnClosed(object sender, EventArgs e)
        {
            _running = false;

            try
            {
                CompositionTarget.Rendering -= OnRendering;
            }
            catch { }

            try
            {
                _mediaPlayer?.Stop();
                _mediaPlayer?.Close();
            }
            catch { }
        }

        private void OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            CompleteSplash();
        }

        private void CompleteSplash()
        {
            if (_completed) return;
            _completed = true;
            _running = false;

            try { CompositionTarget.Rendering -= OnRendering; } catch { }
            try { _mediaPlayer?.Stop(); } catch { }

            Completed?.Invoke(this, EventArgs.Empty);
            Close();
        }

        // ================= ЗАГРУЗКА РЕСУРСОВ =================
        private void LoadAssets()
        {
            BitmapSource bg = LoadBitmap(BgFileName);
            if (bg != null)
            {
                BgImage.Source = bg;
            }

            BitmapSource logo = LoadBitmap(LogoFileName);
            if (logo != null)
            {
                LogoImage.Source = RemoveBlackBackground(logo);
            }
        }

        private static string FindFile(string fileName)
        {
            try
            {
                string baseDir = AppContext.BaseDirectory;

                string[] candidates =
                {
                    Path.Combine(baseDir, fileName),
                    Path.Combine(baseDir, "Resources", fileName),
                    Path.Combine(Environment.CurrentDirectory, fileName),
                    Path.Combine(Environment.CurrentDirectory, "Resources", fileName)
                };

                foreach (var c in candidates)
                {
                    if (File.Exists(c)) return c;
                }
            }
            catch { }

            return null;
        }

        private static BitmapSource LoadBitmap(string fileName)
        {
            try
            {
                string path = FindFile(fileName);
                if (path != null)
                {
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.UriSource = new Uri(path, UriKind.Absolute);
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.EndInit();
                    bmp.Freeze();
                    return bmp;
                }

                var res = new BitmapImage();
                res.BeginInit();
                res.UriSource = new Uri($"pack://application:,,,/{fileName}", UriKind.Absolute);
                res.CacheOption = BitmapCacheOption.OnLoad;
                res.EndInit();
                res.Freeze();
                return res;
            }
            catch
            {
                return null;
            }
        }

        // Программное удаление чёрного фона у логотипа с сохранением красных подтёков/свечения
        private static BitmapSource RemoveBlackBackground(BitmapSource source)
        {
            try
            {
                var formatted = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);

                int width = formatted.PixelWidth;
                int height = formatted.PixelHeight;
                int stride = width * 4;

                byte[] pixels = new byte[stride * height];
                formatted.CopyPixels(pixels, stride, 0);

                for (int i = 0; i < pixels.Length; i += 4)
                {
                    byte b = pixels[i];
                    byte g = pixels[i + 1];
                    byte r = pixels[i + 2];

                    int maxRgb = Math.Max(r, Math.Max(g, b));
                    byte alpha;

                    if (maxRgb <= 16)
                    {
                        alpha = 0;
                    }
                    else if (maxRgb < 64)
                    {
                        alpha = (byte)((maxRgb - 16) * 255 / (64 - 16));

                        // Сохраняем тёмно-красное свечение/капли
                        if (r > 24 && r > g * 1.45 && r > b * 1.45)
                        {
                            int boost = (int)(alpha * 1.45);
                            if (boost > 255) boost = 255;
                            alpha = (byte)boost;
                        }
                    }
                    else
                    {
                        alpha = 255;
                    }

                    pixels[i + 3] = alpha;
                }

                var result = BitmapSource.Create(
                    width, height, formatted.DpiX, formatted.DpiY,
                    PixelFormats.Bgra32, null, pixels, stride);

                result.Freeze();
                return result;
            }
            catch
            {
                return source;
            }
        }

        private void PlayIntroAudio()
        {
            try
            {
                string path = FindFile(AudioFileName);
                _mediaPlayer = new MediaPlayer();

                if (path != null)
                {
                    _mediaPlayer.Open(new Uri(path, UriKind.Absolute));
                }
                else
                {
                    _mediaPlayer.Open(new Uri("pack://application:,,,/" + AudioFileName, UriKind.Absolute));
                }

                _mediaPlayer.Volume = 1.0;
                _mediaPlayer.Play();
            }
            catch
            {
                // Нет файла или плеер не поддерживает — сплэш работает без звука
            }
        }

        private void BuildMuzzleSchedule()
        {
            // Позиции стволов в мировой сцене 1280x720 по кадру перестрелки у ангара
            double[][] muzzles =
            {
                new double[] { 575, 325, 155, -8 },   // бегущий в центре-слева
                new double[] { 855, 470, 125, 176 },  // стрелок у красной машины
                new double[] { 235, 495, 115, 4 },    // стрелок у синей машины
                new double[] { 640, 545, 95, 0 },     // стрелок у ворот ангара
                new double[] { 720, 535, 95, 8 }      // второй у ворот
            };

            var list = new List<MuzzleEvent>();

            double t = 0.06;
            int idx = 0;

            while (t < 2.45)
            {
                var m = muzzles[idx % muzzles.Length];
                list.Add(new MuzzleEvent
                {
                    Time = t,
                    X = m[0] + (_rng.NextDouble() - 0.5) * 14,
                    Y = m[1] + (_rng.NextDouble() - 0.5) * 10,
                    Size = m[2] * (0.85 + _rng.NextDouble() * 0.3),
                    Angle = m[3] + (_rng.NextDouble() - 0.5) * 12
                });

                t += 0.085 + _rng.NextDouble() * 0.12;
                idx++;
            }

            _muzzleEvents = list.ToArray();
        }

        // ================= ЦИКЛ 60 FPS =================
        private void OnRendering(object sender, EventArgs e)
        {
            if (!_running || _completed) return;

            double t = _sw.Elapsed.TotalSeconds;

            if (t >= Duration)
            {
                ApplyFrame(Duration);
                CompleteSplash();
                return;
            }

            ApplyFrame(t);
        }

        private void ApplyFrame(double t)
        {
            // 1. КАМЕРА + ТРЯСКА
            double camScale, camTx, camTy, camRot;
            double shakeX = 0, shakeY = 0, shakeRot = 0;

            double baseScale = 1.08;

            if (t < 2.5)
            {
                // 0.0–2.5: жёсткая перестрелка, напряжённая тряска камеры
                double u = t;

                camScale = baseScale + 0.015 * Math.Sin(u * 3.1);
                camTx = Math.Sin(u * 1.7) * 10;
                camTy = Math.Cos(u * 1.3) * 8;
                camRot = Math.Sin(u * 1.1) * 0.35;

                shakeX = Math.Sin(u * 47.0) * 3.4 + Math.Sin(u * 73.0 + 1.3) * 1.9;
                shakeY = Math.Cos(u * 53.0) * 2.9 + Math.Sin(u * 89.0 + 0.7) * 1.6;
                shakeRot = Math.Sin(u * 41.0) * 0.35;
            }
            else if (t < 4.2)
            {
                // 2.5–4.2: стремительный взлёт камеры вверх к крыше (+35% зум, сдвиг фона вниз)
                double u = (t - 2.5) / (4.2 - 2.5);
                double ease = u * u * (3.0 - 2.0 * u);
                double accel = Math.Pow(u, 1.35);

                double endScale = baseScale * 1.35;
                camScale = baseScale + (endScale - baseScale) * accel;

                double targetTx = (640.0 - RoofX) * endScale + (ImpactScreenX - 640.0);
                double targetTy = (360.0 - RoofY) * endScale + (ImpactScreenY - 360.0);

                camTx = (Math.Sin(2.5 * 1.7) * 10) * (1 - ease) + targetTx * accel;
                camTy = (Math.Cos(2.5 * 1.3) * 8) * (1 - ease) + targetTy * accel;
                camRot = (Math.Sin(2.5 * 1.1) * 0.35) * (1 - ease);

                shakeX = Math.Sin(t * 60.0) * 1.2 * u;
                shakeY = Math.Cos(t * 65.0) * 1.0 * u;
            }
            else
            {
                // 4.2–7.0: фиксация на крыше ангара + ударная тряска с 4.5s
                double endScale = baseScale * 1.35;
                camScale = endScale;

                camTx = (640.0 - RoofX) * endScale + (ImpactScreenX - 640.0);
                camTy = (360.0 - RoofY) * endScale + (ImpactScreenY - 360.0);
                camRot = 0;

                if (t >= 4.5)
                {
                    double dt = t - 4.5;
                    double decay = Math.Exp(-dt * 8.5);

                    shakeX = Math.Sin(dt * 95.0) * 38.0 * decay + Math.Sin(t * 19.0) * 1.3;
                    shakeY = Math.Cos(dt * 110.0) * 32.0 * decay + Math.Cos(t * 17.0) * 1.1;
                    shakeRot = Math.Sin(dt * 80.0) * 2.8 * decay + Math.Sin(t * 11.0) * 0.12;
                }
            }

            CamScale.ScaleX = camScale;
            CamScale.ScaleY = camScale;
            CamTranslate.X = camTx;
            CamTranslate.Y = camTy;
            CamRotate.Angle = camRot;

            ShakeTranslate.X = shakeX;
            ShakeTranslate.Y = shakeY;
            ShakeRotate.Angle = shakeRot;

            // 2. ВСПЫШКИ ВЫСТРЕЛОВ (0.0–2.5s)
            MuzzleCanvas.Children.Clear();
            double fullFlash = 0.0;

            if (t >= 0.0 && t < 2.55 && _muzzleEvents != null)
            {
                foreach (var ev in _muzzleEvents)
                {
                    double dt = t - ev.Time;
                    if (dt < 0 || dt > 0.085) continue;

                    double k = 1.0 - dt / 0.085;
                    double sz = ev.Size * (0.75 + 0.55 * (1.0 - k));

                    DrawMuzzleFlash(ev.X, ev.Y, sz, ev.Angle, k);

                    fullFlash = Math.Max(fullFlash, k * 0.22);
                }
            }

            MuzzleFullFlash.Opacity = fullFlash;

            // 3. ЗАТЕМНЕНИЕ / КОНТРАСТ НА 2.5–4.2s
            if (t < 2.5)
            {
                DarkOverlay.Opacity = 0.0;
            }
            else if (t < 4.2)
            {
                double u = (t - 2.5) / (4.2 - 2.5);
                DarkOverlay.Opacity = 0.45 * u;
            }
            else if (t < 4.5)
            {
                DarkOverlay.Opacity = 0.45;
            }
            else
            {
                double dt = t - 4.5;
                DarkOverlay.Opacity = 0.45 + 0.15 * Math.Min(1.0, dt * 2.0);
            }

            // 4. ЛОГОТИП: ВБИВАНИЕ (4.2–4.5) И ПУЛЬСАЦИЯ (4.5–7.0)
            if (t < 4.2)
            {
                LogoImage.Opacity = 0;
                LogoScale.ScaleX = 3.0;
                LogoScale.ScaleY = 3.0;
                LogoTranslate.Y = -240;
            }
            else if (t < 4.5)
            {
                double u = (t - 4.2) / 0.3;
                double easeIn = Math.Pow(u, 1.6);

                LogoImage.Opacity = Math.Min(1.0, u * 4.0);

                double scale = 3.0 - 2.0 * easeIn;
                LogoScale.ScaleX = scale;
                LogoScale.ScaleY = scale;

                double yStart = -240.0;
                double yEnd = 0.0; // уже выровнен по ImpactScreenY (Canvas.Top=105 + 215 = 320)
                LogoTranslate.Y = yStart + (yEnd - yStart) * easeIn;
                LogoRotate.Angle = (1.0 - u) * -4.0;

                LogoGlow.BlurRadius = 38;
                LogoGlow.Opacity = 0.75;
            }
            else
            {
                double dt = t - 4.5;

                double recoil = Math.Exp(-dt * 18.0) * Math.Sin(dt * 45.0) * 0.055;
                double pulse = 1.0 + 0.012 * Math.Sin(dt * 6.8);

                LogoScale.ScaleX = 1.0 + recoil + (pulse - 1.0);
                LogoScale.ScaleY = 1.0 + recoil + (pulse - 1.0);
                LogoRotate.Angle = Math.Sin(dt * 20.0) * 0.4 * Math.Exp(-dt * 6.0);
                LogoTranslate.Y = 0;
                LogoImage.Opacity = 1.0;

                double glowPulse = 0.5 + 0.5 * Math.Sin(dt * 6.8);
                LogoGlow.BlurRadius = 26 + 26 * glowPulse;
                LogoGlow.Opacity = 0.55 + 0.45 * glowPulse;
            }

            // 5. ТРЕЩИНЫ НА КРЫШЕ (с 4.5s)
            if (t >= 4.5 && !_impactDone)
            {
                _impactDone = true;
                DrawRoofCracks();
            }

            // Пульсация свечения трещин
            if (t >= 4.5)
            {
                double dt = t - 4.5;
                double p = 0.82 + 0.18 * Math.Sin(dt * 6.8);
                CracksCanvas.Opacity = p;
            }

            // 6. КРАСНО-БЕЛАЯ УДАРНАЯ ВСПЫШКА НА 4.5s
            if (t >= 4.5 && t < 4.85)
            {
                double dt = t - 4.5;
                double flash = Math.Exp(-dt * 24.0);
                ImpactFlash.Opacity = Math.Clamp(flash * 0.95, 0, 1);
            }
            else
            {
                ImpactFlash.Opacity = 0;
            }

            // 7. HUD ЗАГРУЗКИ (4.6–7.0)
            if (t < 4.5)
            {
                LoadingHud.Opacity = 0;
            }
            else
            {
                double appear = Math.Clamp((t - 4.5) / 0.35, 0, 1);
                LoadingHud.Opacity = appear;

                double prog = Math.Clamp((t - 4.6) / (7.0 - 4.6), 0, 1);
                double barWidth = 820.0 * prog;

                ProgressFill.Width = barWidth;
                ProgressGloss.Width = Math.Max(0, barWidth - 4);

                int pct = (int)Math.Round(prog * 100.0);
                PercentText.Text = $"{pct}%";

                if (pct < 30)
                    StatusText.Text = "ИНИЦИАЛИЗАЦИЯ СИСТЕМЫ...";
                else if (pct < 65)
                    StatusText.Text = "СИНХРОНИЗАЦИЯ ОВЕРЛЕЯ...";
                else if (pct < 94)
                    StatusText.Text = "КАЛИБРОВКА ПРОФИЛЕЙ...";
                else
                    StatusText.Text = "ГОТОВО К ЗАПУСКУ";
            }

            // 8. FADE-OUT ЗВУКА 5.5–7.0s
            try
            {
                if (_mediaPlayer != null)
                {
                    if (t < 5.5)
                    {
                        _mediaPlayer.Volume = 1.0;
                    }
                    else if (t < 7.0)
                    {
                        double v = 1.0 - (t - 5.5) / 1.5;
                        _mediaPlayer.Volume = Math.Clamp(v, 0.0, 1.0);
                    }
                    else
                    {
                        _mediaPlayer.Volume = 0.0;
                    }
                }
            }
            catch { }
        }

        // ================= ВСПЫШКИ ВЫСТРЕЛОВ =================
        private void DrawMuzzleFlash(double x, double y, double size, double angleDeg, double life)
        {
            var container = new Canvas();
            Canvas.SetLeft(container, x);
            Canvas.SetTop(container, y);

            var core = new Ellipse
            {
                Width = size * 0.9,
                Height = size * 0.65,
                Opacity = Math.Clamp(life * 1.2, 0, 1)
            };
            var coreBrush = new RadialGradientBrush
            {
                GradientOrigin = new Point(0.35, 0.5),
                Center = new Point(0.35, 0.5),
                RadiusX = 0.65,
                RadiusY = 0.55
            };
            coreBrush.GradientStops.Add(new GradientStop(Color.FromRgb(255, 255, 235), 0));
            coreBrush.GradientStops.Add(new GradientStop(Color.FromRgb(255, 210, 80), 0.35));
            coreBrush.GradientStops.Add(new GradientStop(Color.FromArgb(180, 255, 110, 0), 0.7));
            coreBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 60, 0), 1));
            core.Fill = coreBrush;

            Canvas.SetLeft(core, -size * 0.35);
            Canvas.SetTop(core, -size * 0.32);
            container.Children.Add(core);

            var streak = new Polygon
            {
                Opacity = Math.Clamp(life * 1.1, 0, 1),
                Fill = new SolidColorBrush(Color.FromArgb(210, 255, 230, 150)),
                Points = new PointCollection
                {
                    new Point(0, -size * 0.08),
                    new Point(size * 0.85, 0),
                    new Point(0, size * 0.08),
                    new Point(-size * 0.2, 0)
                }
            };
            container.Children.Add(streak);

            container.RenderTransform = new RotateTransform(angleDeg, 0, 0);
            MuzzleCanvas.Children.Add(container);
        }

        // ================= ПРОЦЕДУРНЫЕ ТРЕЩИНЫ НА КРЫШЕ =================
        private void DrawRoofCracks()
        {
            CracksCanvas.Children.Clear();

            // Тёмная вмятина/разлом под логотипом
            var crater = new Ellipse
            {
                Width = 480,
                Height = 310,
                Opacity = 0.88
            };
            var craterBrush = new RadialGradientBrush();
            craterBrush.GradientStops.Add(new GradientStop(Color.FromArgb(235, 8, 0, 0), 0));
            craterBrush.GradientStops.Add(new GradientStop(Color.FromArgb(175, 28, 0, 0), 0.45));
            craterBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0, 0, 0, 0), 1));
            crater.Fill = craterBrush;
            Canvas.SetLeft(crater, RoofX - 240);
            Canvas.SetTop(crater, RoofY - 155);
            CracksCanvas.Children.Add(crater);

            int mainCount = 18;

            for (int i = 0; i < mainCount; i++)
            {
                double angle = (Math.PI * 2.0 * i / mainCount) + (_rng.NextDouble() - 0.5) * 0.18;
                double len = 110 + _rng.NextDouble() * 195;

                if (Math.Abs(Math.Cos(angle)) > 0.75)
                    len *= 1.25;

                Point p0 = new Point(RoofX + Math.Cos(angle) * 35, RoofY + Math.Sin(angle) * 22);
                Point p1 = new Point(
                    RoofX + Math.Cos(angle + (_rng.NextDouble() - 0.5) * 0.35) * len * 0.55,
                    RoofY + Math.Sin(angle + (_rng.NextDouble() - 0.5) * 0.35) * len * 0.36);

                Point p2 = new Point(
                    RoofX + Math.Cos(angle + (_rng.NextDouble() - 0.5) * 0.5) * len,
                    RoofY + Math.Sin(angle + (_rng.NextDouble() - 0.5) * 0.5) * len * 0.68);

                DrawCrackBranch(p0, p1, p2, 6.5 - (i % 3) * 1.2);

                int sub = 1 + _rng.Next(0, 2);
                for (int s = 0; s < sub; s++)
                {
                    double tSub = 0.35 + _rng.NextDouble() * 0.45;
                    Point mid = new Point(
                        p0.X + (p2.X - p0.X) * tSub,
                        p0.Y + (p2.Y - p0.Y) * tSub);

                    double subAngle = angle + (_rng.NextDouble() > 0.5 ? 1 : -1) * (0.45 + _rng.NextDouble() * 0.5);
                    double subLen = 45 + _rng.NextDouble() * 80;

                    Point sm = new Point(
                        mid.X + Math.Cos(subAngle) * subLen * 0.5,
                        mid.Y + Math.Sin(subAngle) * subLen * 0.35);

                    Point se = new Point(
                        mid.X + Math.Cos(subAngle + (_rng.NextDouble() - 0.5) * 0.4) * subLen,
                        mid.Y + Math.Sin(subAngle + (_rng.NextDouble() - 0.5) * 0.4) * subLen * 0.65);

                    DrawCrackBranch(mid, sm, se, 3.6);
                }
            }
        }

        private void DrawCrackBranch(Point a, Point b, Point c, double baseWidth)
        {
            var geo = new PathGeometry();
            var fig = new PathFigure { StartPoint = a, IsClosed = false, IsFilled = false };
            fig.Segments.Add(new PolyLineSegment(new PointCollection { b, c }, true));
            geo.Figures.Add(fig);

            var glow = new Path
            {
                Data = geo,
                Stroke = new SolidColorBrush(Color.FromArgb(180, 255, 20, 20)),
                StrokeThickness = baseWidth * 3.1,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
                Opacity = 0.75,
                Effect = new DropShadowEffect
                {
                    Color = Color.FromRgb(255, 0, 0),
                    BlurRadius = 20,
                    ShadowDepth = 0,
                    Opacity = 0.95
                }
            };
            CracksCanvas.Children.Add(glow);

            var dark = new Path
            {
                Data = geo,
                Stroke = new SolidColorBrush(Color.FromRgb(10, 0, 0)),
                StrokeThickness = baseWidth * 1.35,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round
            };
            CracksCanvas.Children.Add(dark);

            var hot = new Path
            {
                Data = geo,
                Stroke = new SolidColorBrush(Color.FromArgb(240, 255, 65, 35)),
                StrokeThickness = Math.Max(1.2, baseWidth * 0.38),
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round
            };
            CracksCanvas.Children.Add(hot);
        }
    }
}
