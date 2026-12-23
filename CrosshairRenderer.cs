using System;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ROBRUNRedux
{
    public class CrosshairRenderer
    {
        private readonly Canvas _canvas;

        public CrosshairRenderer(Canvas canvas)
        {
            _canvas = canvas ?? throw new ArgumentNullException(nameof(canvas));
        }

        public void Redraw()
        {
            _canvas.Children.Clear();

            if (!Settings.CrosshairEnabled) return;
            if (!GameDetector.IsGameActive()) return;

            double w = _canvas.ActualWidth;
            double h = _canvas.ActualHeight;
            if (w <= 0 || h <= 0) return;

            double cx = w / 2.0;
            double cy = h / 2.0;

            Color color = Settings.CrosshairColor;
            color.A = (byte)Math.Clamp(255.0 * Settings.CrosshairOpacity, 0, 255);

            double size = Settings.CrosshairSize;
            double thickness = Settings.CrosshairThickness;
            double gap = Settings.CrosshairGap;
            int style = Settings.CrosshairStyle;

            if (style == 0)
            {
                DrawDot(cx, cy, size, color);
            }
            else if (style == 1)
            {
                DrawCross(cx, cy, size, thickness, gap, color);
            }
            else if (style == 2)
            {
                DrawCross(cx, cy, size, thickness, gap, color);
                DrawDot(cx, cy, Math.Max(2.0, thickness * 1.8), color);
            }
            else if (style == 3)
            {
                DrawCircle(cx, cy, size, thickness, color);
            }
        }

        private void DrawLine(double x1, double y1, double x2, double y2, double thickness, Color color)
        {
            double opacity = color.A / 255.0;

            if (Settings.CrosshairOutline)
            {
                _canvas.Children.Add(new Line
                {
                    X1 = x1, Y1 = y1, X2 = x2, Y2 = y2,
                    Stroke = Brushes.Black,
                    StrokeThickness = thickness + 2.0,
                    StrokeStartLineCap = PenLineCap.Flat,
                    StrokeEndLineCap = PenLineCap.Flat,
                    Opacity = opacity
                });
            }

            _canvas.Children.Add(new Line
            {
                X1 = x1, Y1 = y1, X2 = x2, Y2 = y2,
                Stroke = new SolidColorBrush(color),
                StrokeThickness = thickness,
                StrokeStartLineCap = PenLineCap.Flat,
                StrokeEndLineCap = PenLineCap.Flat
            });
        }

        private void DrawDot(double cx, double cy, double diameter, Color color)
        {
            double r = diameter / 2.0;
            double opacity = color.A / 255.0;

            if (Settings.CrosshairOutline)
            {
                var outline = new Ellipse
                {
                    Width = diameter + 2.0,
                    Height = diameter + 2.0,
                    Fill = Brushes.Black,
                    Opacity = opacity
                };
                Canvas.SetLeft(outline, cx - r - 1.0);
                Canvas.SetTop(outline, cy - r - 1.0);
                _canvas.Children.Add(outline);
            }

            var dot = new Ellipse
            {
                Width = diameter,
                Height = diameter,
                Fill = new SolidColorBrush(color)
            };
            Canvas.SetLeft(dot, cx - r);
            Canvas.SetTop(dot, cy - r);
            _canvas.Children.Add(dot);
        }

        private void DrawCross(double cx, double cy, double size, double thickness, double gap, Color color)
        {
            DrawLine(cx, cy - gap - size, cx, cy - gap, thickness, color);
            DrawLine(cx, cy + gap, cx, cy + gap + size, thickness, color);
            DrawLine(cx - gap - size, cy, cx - gap, cy, thickness, color);
            DrawLine(cx + gap, cy, cx + gap + size, cy, thickness, color);
        }

        private void DrawCircle(double cx, double cy, double diameter, double thickness, Color color)
        {
            double opacity = color.A / 255.0;
            double outerSize = diameter + thickness;

            if (Settings.CrosshairOutline)
            {
                var outline = new Ellipse
                {
                    Width = outerSize + 2.0,
                    Height = outerSize + 2.0,
                    Stroke = Brushes.Black,
                    StrokeThickness = thickness + 2.0,
                    Opacity = opacity
                };
                Canvas.SetLeft(outline, cx - outerSize / 2.0 - 1.0);
                Canvas.SetTop(outline, cy - outerSize / 2.0 - 1.0);
                _canvas.Children.Add(outline);
            }

            var circle = new Ellipse
            {
                Width = outerSize,
                Height = outerSize,
                Stroke = new SolidColorBrush(color),
                StrokeThickness = thickness
            };
            Canvas.SetLeft(circle, cx - outerSize / 2.0);
            Canvas.SetTop(circle, cy - outerSize / 2.0);
            _canvas.Children.Add(circle);
        }
    }
}
