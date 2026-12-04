using System;
using System.Windows;
using System.Windows.Media;

namespace TeacherPowerToys
{
    internal sealed class FishBackdrop : FrameworkElement
    {
        private static readonly Geometry Fish = Geometry.Parse("M0,12 C8,4 23,3 32,11 L43,4 L41,12 L43,20 L32,13 C23,22 8,20 0,12 Z");
        private static readonly Geometry Fin = Geometry.Parse("M12,10 L17,4 L23,7 M16,14 L21,18 L23,15");
        private static readonly Brush Watermark = Ui.Color("#2557A2BC");
        private static readonly Pen Edge = new Pen(Ui.Color("#3874C3D0"), 1.15);

        protected override void OnRender(DrawingContext canvas)
        {
            var random = new Random(4310);
            DrawSchool(canvas, random, .77, .29, 12, 1);
            DrawSchool(canvas, random, .23, .69, 16, -.8);
            DrawSchool(canvas, random, .83, .88, 18, 1);
        }

        private void DrawSchool(DrawingContext canvas, Random random, double x, double y, int count, double direction)
        {
            for (int index = 0; index < count; index++)
            {
                double dx = random.NextDouble() - .5;
                double dy = random.NextDouble() - .5;
                double size = .33 + .68 * random.NextDouble();
                double left = ActualWidth * (x + dx * .34);
                double top = ActualHeight * (y + dy * .19 - dx * .09);
                canvas.PushTransform(new MatrixTransform(size * direction, -size * .07, 0, size, left, top));
                canvas.DrawGeometry(Watermark, Edge, Fish);
                canvas.DrawGeometry(null, Edge, Fin);
                canvas.Pop();
            }
        }
    }

    internal sealed class OceanBackdrop : FrameworkElement
    {
        private static readonly Brush Water = new LinearGradientBrush(
            (Color)ColorConverter.ConvertFromString("#10253C"),
            (Color)ColorConverter.ConvertFromString("#105665"), new Point(.14, 1), new Point(1, 0));
        private static readonly Pen Contour = new Pen(Ui.Color("#267E96A9"), 1);
        private static readonly Pen Sonar = new Pen(Ui.Color("#5A6EDFD9"), 1);
        private static readonly Pen Marker = new Pen(Ui.Color("#8CD6FFF6"), 1);
        private static readonly Brush Speck = Ui.Color("#5B7AD0DA");

        protected override void OnRender(DrawingContext canvas)
        {
            double width = ActualWidth;
            double height = ActualHeight;
            var center = new Point(width * .80, height * .57);
            canvas.DrawRectangle(Water, null, new Rect(RenderSize));

            for (int index = 0; index < 9; index++)
            {
                double y = height * (.30 + index * .10);
                var contour = new StreamGeometry();
                using (var line = contour.Open())
                {
                    line.BeginFigure(new Point(width * .25, y), false, false);
                    line.BezierTo(new Point(width * .50, y - 100), new Point(width * .82, y + 145), new Point(width, y - 15), true, false);
                }
                canvas.DrawGeometry(null, Contour, contour);
            }

            var random = new Random(183);
            for (int index = 0; index < 48; index++)
            {
                var point = new Point(width * (.38 + .62 * random.NextDouble()), height * random.NextDouble());
                double radius = index % 6 == 0 ? 1.7 : .7;
                canvas.DrawEllipse(Speck, null, point, radius, radius);
            }

            double step = height * .15;
            for (int index = 1; index <= 5; index++)
                canvas.DrawEllipse(null, Sonar, center, step * index, step * index);
            for (int index = 0; index < 24; index++)
            {
                double theta = Math.PI * index / 12;
                var vector = new Vector(Math.Cos(theta), Math.Sin(theta));
                double radius = step * 4;
                canvas.DrawLine(Marker, center + vector * (radius - 4), center + vector * (radius + 4));
            }
            canvas.DrawLine(Marker, new Point(center.X, 0), new Point(center.X, height));
            canvas.DrawLine(Marker, new Point(center.X - step * 5, center.Y), new Point(center.X + step * 5, center.Y));
            canvas.DrawLine(Marker, center, center + new Vector(step * 2.9, -step * 3));
            canvas.DrawEllipse(Ui.Accent, null, center, 3.5, 3.5);
            canvas.DrawEllipse(Ui.Accent, null, center + new Vector(step * 2.9, -step * 3), 3, 3);
            canvas.DrawEllipse(Ui.Accent, null, center + new Vector(-step * 1.8, -step * .8), 2, 2);
        }
    }
}
