using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace ROBRUNRedux
{
    public partial class SplashWindow : Window
    {
        // имена файлов: чтобы заменить картинку или звук, загрузи файл с тем же именем
        const string BackFile = "IMG_57c705b0-6be7-4711-ab6e-d75dd5ee70fc.jpg";
        const string LogoFile = "file_00000000802482468db58ebf3a78cf59.png";
        const string SoundFile = "splash_intro.mp3";

        readonly Stopwatch _sw = new Stopwatch();
        readonly Random _rng = new Random(7);
        readonly Canvas _scene = new Canvas { Width = 1920, Height = 1080 };
        readonly Canvas _cracks = new Canvas();
        readonly ScaleTransform _zoom = new ScaleTransform(), _logoScale = new ScaleTransform(), _crackScale = new ScaleTransform(0, 0, 1300, 330);
        readonly TranslateTransform _move = new TranslateTransform();
        readonly Ellipse[] _shots = new Ellipse[4];
        readonly DropShadowEffect _glow = new DropShadowEffect { Color = Colors.Red, ShadowDepth = 0, BlurRadius = 30 };
        readonly MediaPlayer _player = new MediaPlayer();
        Rectangle _dark, _flash, _black, _bar;
        Image _logo;
        Grid _loading;
        TextBlock _status;
        bool _done;

        public SplashWindow()
        {
            InitializeComponent();
            Build();
            Loaded += (_, _) => { PlaySound(); _sw.Start(); CompositionTarget.Rendering += Frame; };
            MouseLeftButtonDown += (_, _) => Finish();
        }

        void Build()
        {
            var camera = new TransformGroup();
            camera.Children.Add(_zoom);
            camera.Children.Add(_move);
            _scene.RenderTransform = camera;
            Root.Children.Add(_scene);

            _scene.Children.Add(new Image { Source = Load(BackFile), Width = 1920, Height = 1080, Stretch = Stretch.UniformToFill });
            _dark = Box(Brushes.Black);
            _scene.Children.Add(_dark);

            Point[] muzzles = { new(905, 505), new(1240, 718), new(430, 735), new(932, 803) };
            for (int i = 0; i < muzzles.Length; i++)
            {
                var fire = new RadialGradientBrush();
                fire.GradientStops.Add(new GradientStop(Colors.White, 0));
                fire.GradientStops.Add(new GradientStop(Color.FromArgb(220, 255, 180, 30), 0.3));
                fire.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 90, 0), 1));
                _shots[i] = new Ellipse { Width = 170, Height = 120, Fill = fire, Opacity = 0 };
                Canvas.SetLeft(_shots[i], muzzles[i].X - 85);
                Canvas.SetTop(_shots[i], muzzles[i].Y - 60);
                _scene.Children.Add(_shots[i]);
            }

            // трещины: красное свечение снизу, чёрный разлом сверху
            for (int i = 0; i < 14; i++)
            {
                var points = new PointCollection { new Point(1300, 330) };
                double angle = i * Math.PI * 2 / 14, x = 1300, y = 330;
                for (int j = 0; j < 5; j++)
                {
                    double a = angle + _rng.NextDouble() - 0.5, len = 35 + _rng.Next(50);
                    x += Math.Cos(a) * len;
                    y += Math.Sin(a) * len * 0.6;
                    points.Add(new Point(x, y));
                }
                _cracks.Children.Add(new Polyline { Points = points, Stroke = Brushes.Red, StrokeThickness = 11, Effect = _glow });
                _cracks.Children.Add(new Polyline { Points = points, Stroke = Brushes.Black, StrokeThickness = 5 });
            }
            _cracks.RenderTransform = _crackScale;
            _scene.Children.Add(_cracks);

            _logo = new Image { Source = CutBlack(Load(LogoFile)), Width = 480, Height = 480, Opacity = 0, Effect = _glow,
                                RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = _logoScale };
            Canvas.SetLeft(_logo, 1060);
            Canvas.SetTop(_logo, 130);
            _scene.Children.Add(_logo);

            _flash = Box(Brushes.White);
            Root.Children.Add(_flash);

            _loading = new Grid { Width = 1100, Height = 110, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 70), Opacity = 0 };
            _status = new TextBlock { Foreground = Brushes.White, FontSize = 28, FontWeight = FontWeights.Bold };
            var beta = new Border { Background = Brushes.DarkRed, Padding = new Thickness(16, 4, 16, 4), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top,
                                    Child = new TextBlock { Text = "BETA 0.2", Foreground = Brushes.White, FontSize = 24, FontWeight = FontWeights.Black } };
            var track = new Border { Height = 16, VerticalAlignment = VerticalAlignment.Bottom, Background = new SolidColorBrush(Color.FromArgb(200, 30, 0, 0)) };
            _bar = new Rectangle { Width = 0, Height = 16, Fill = Brushes.Red, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom,
                                   Effect = new DropShadowEffect { Color = Colors.Red, ShadowDepth = 0, BlurRadius = 25 } };
            foreach (UIElement item in new UIElement[] { _status, beta, track, _bar }) _loading.Children.Add(item);
            Root.Children.Add(_loading);

            _black = Box(Brushes.Black);
            Root.Children.Add(_black);
        }

        static Rectangle Box(Brush brush) => new Rectangle { Width = 1920, Height = 1080, Fill = brush, Opacity = 0, IsHitTestVisible = false };

        static BitmapSource Load(string name)
        {
            try { return new BitmapImage(new Uri("pack://application:,,,/" + name)); }
            catch { return null; }
        }

        // тёмный фон логотипа становится прозрачным
        static BitmapSource CutBlack(BitmapSource source)
        {
            if (source == null) return null;
            var image = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
            int w = image.PixelWidth, h = image.PixelHeight;
            var px = new byte[w * h * 4];
            image.CopyPixels(px, w * 4, 0);
            for (int i = 0; i < px.Length; i += 4)
            {
                int light = Math.Max(px[i], Math.Max(px[i + 1], px[i + 2]));
                px[i + 3] = (byte)Math.Clamp((light - 45) * 6, 0, 255);
            }
            return BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgra32, null, px, w * 4);
        }

        void PlaySound()
        {
            try
            {
                var res = Application.GetResourceStream(new Uri("pack://application:,,,/" + SoundFile));
                string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), SoundFile);
                using (var file = System.IO.File.Create(path)) res.Stream.CopyTo(file);
                _player.Open(new Uri(path));
                _player.Volume = 1;
                _player.Play();
            }
            catch { }
        }

        static double Part(double t, double from, double to) => Math.Clamp((t - from) / (to - from), 0, 1);
        static double Mix(double a, double b, double k) => a + (b - a) * k;

        void Frame(object sender, EventArgs e)
        {
            double t = _sw.Elapsed.TotalSeconds;
            if (t >= 7) { Finish(); return; }

            // камера: перестрелка, подлёт к крыше, вход внутрь ангара
            double rise = Math.Pow(Part(t, 2.5, 4.2), 2), dive = Math.Pow(Part(t, 6.1, 7), 2);
            double s = Mix(Mix(1.06, 1.43, rise), 2.7, dive);
            double fx = Mix(Mix(960, 1248, rise), 1060, dive);
            double fy = Mix(Mix(540, 378, rise), 690, dive);
            double shake = t < 2.5 ? 7 : t >= 4.5 ? 3 + 40 * Math.Max(0, 1 - (t - 4.5) * 2.5) : 2;
            _zoom.ScaleX = _zoom.ScaleY = s;
            _move.X = 960 - fx * s + (_rng.NextDouble() - 0.5) * shake;
            _move.Y = 540 - fy * s + (_rng.NextDouble() - 0.5) * shake;
            _dark.Opacity = 0.45 * rise;

            double fired = 0;
            for (int i = 0; i < _shots.Length; i++)
            {
                bool on = t < 3.2 && (t * 9 + i * 1.7) % (2.3 + i * 0.4) < 0.6;
                _shots[i].Opacity = on ? 1 : 0;
                if (on) fired = 0.08;
            }

            // удар логотипа
            double fall = Part(t, 4.2, 4.5);
            _logo.Opacity = fall > 0 ? 1 : 0;
            _logoScale.ScaleX = _logoScale.ScaleY = 3 - 2 * fall * fall;
            _crackScale.ScaleX = _crackScale.ScaleY = Part(t, 4.5, 4.65);
            _glow.BlurRadius = 30 + 18 * Math.Sin(t * 6);

            double hit = t >= 4.5 ? Math.Max(0, 1 - (t - 4.5) * 4) : 0;
            _flash.Fill = hit > 0.5 ? Brushes.White : hit > 0 ? Brushes.Red : Brushes.Orange;
            _flash.Opacity = hit > 0 ? hit * 0.85 : fired;

            // загрузка и затухание
            double load = Part(t, 4.8, 6.9);
            _loading.Opacity = Part(t, 4.6, 4.9);
            _bar.Width = 1100 * load;
            string step = load < 0.35 ? "ЗАРЯЖАЕМ СТВОЛЫ" : load < 0.7 ? "ВСКРЫВАЕМ КРЫШУ" : load < 1 ? "ЗАХОДИМ ВНУТРЬ" : "ГОТОВО";
            _status.Text = $"{step}  {(int)(load * 100)}%";
            _black.Opacity = Part(t, 6.6, 7);
            _player.Volume = 1 - Part(t, 5.5, 7);
        }

        void Finish()
        {
            if (_done) return;
            _done = true;
            CompositionTarget.Rendering -= Frame;
            _player.Close();
            var main = new MainWindow();
            Application.Current.MainWindow = main;
            main.Show();
            Close();
        }
    }
}
