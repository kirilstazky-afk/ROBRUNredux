using System;
using System.IO;
using System.Media;
using System.Runtime.InteropServices;
using System.Windows.Threading;

namespace ROBRUNRedux
{
    // Тихие выстрелы с глушителем: звуки создаются в коде, файлы не нужны.
    // Клавиши 1/2/3 выбирают пистолет / дробовик / автомат, ЛКМ стреляет.
    public static class AudioDucker
    {
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll")] static extern bool GetCursorInfo(ref CursorInfo info);

        [StructLayout(LayoutKind.Sequential)]
        struct CursorInfo { public int Size, Flags; public IntPtr Cursor; public int X, Y; }

        // курсор виден = открыто меню или инвентарь, там не стреляем
        static bool CursorVisible()
        {
            var info = new CursorInfo { Size = Marshal.SizeOf<CursorInfo>() };
            return GetCursorInfo(ref info) && (info.Flags & 1) != 0;
        }

        static SoundPlayer[] _sounds;
        static DispatcherTimer _timer;
        static int _weapon = -1; // -1: оружие не в руках
        static bool _wasDown;
        static long _last;

        public static void InitWavs()
        {
            //                 длительность, спад, мягкость, бас Гц, громкость
            _sounds = new[]
            {
                Make(0.16, 38, 0.25, 160, 0.30),
                Make(0.34, 16, 0.12, 80, 0.45),
                Make(0.11, 48, 0.32, 130, 0.28)
            };
            _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(15) };
            _timer.Tick += (s, e) => Tick();
            _timer.Start();
        }

        static void Tick()
        {
            // слоты игры: 1 автомат, 2 пистолет, 3-6 предметы (без звука)
            if (GetAsyncKeyState(0x31) < 0) _weapon = 2;
            if (GetAsyncKeyState(0x32) < 0) _weapon = 0;
            for (int key = 0x33; key <= 0x36; key++)
                if (GetAsyncKeyState(key) < 0) _weapon = -1;

            bool down = GetAsyncKeyState(0x01) < 0;
            bool shoot = down && (!_wasDown || (_weapon == 2 && Environment.TickCount64 - _last >= 110));
            _wasDown = down;

            if (shoot && _weapon >= 0 && !CursorVisible() && Settings.SoundReduxEnabled && GameDetector.IsGameActive())
            {
                _last = Environment.TickCount64;
                _sounds[_weapon].Play();
            }
        }

        static SoundPlayer Make(double seconds, double decay, double soft, double bass, double volume)
        {
            const int rate = 44100;
            int n = (int)(rate * seconds);
            var stream = new MemoryStream();
            var w = new BinaryWriter(stream);
            w.Write("RIFF".ToCharArray()); w.Write(36 + n * 2);
            w.Write("WAVEfmt ".ToCharArray()); w.Write(16);
            w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2);
            w.Write((short)2); w.Write((short)16);
            w.Write("data".ToCharArray()); w.Write(n * 2);

            var random = new Random(7);
            double noise = 0;
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)rate;
                noise += soft * (random.NextDouble() * 2 - 1 - noise); // приглушённый "пшик"
                double v = noise * 1.6 * Math.Exp(-t * decay)
                         + 0.6 * Math.Sin(2 * Math.PI * bass * t) * Math.Exp(-t * decay * 1.5)
                         + (random.NextDouble() - 0.5) * Math.Exp(-t * 500); // щелчок затвора
                double fade = Math.Min(1, Math.Min(t / 0.002, (seconds - t) / 0.01));
                w.Write((short)(Math.Clamp(v * fade * volume, -1, 1) * 32767));
            }
            stream.Position = 0;
            var player = new SoundPlayer(stream);
            player.Load();
            return player;
        }

        public static void PlayRedux() => _sounds?[Math.Max(0, _weapon)].Play();
        public static void PlayDefault() => SystemSounds.Asterisk.Play();
        public static void Shutdown() => _timer?.Stop();
    }
}
