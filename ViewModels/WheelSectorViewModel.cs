using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;

namespace WpfApp8.ViewModels
{
    public class WheelSectorViewModel
    {
        public StudentViewModel Student { get; }
        public double StartAngle { get; }      // 0 = 3 часа, по часовой
        public double SweepAngle { get; }
        public double CenterAngle => StartAngle + SweepAngle / 2.0;

        public Geometry Geometry { get; }
        public Brush FillBrush { get; }
        public string Label { get; }

        // Для Canvas-позиционирования подписи
        public double LabelX { get; }
        public double LabelY { get; }
        public double LabelAngle { get; }

        public WheelSectorViewModel(StudentViewModel student, double startAngle, double sweepAngle, Brush fill)
        {
            Student = student;
            StartAngle = startAngle;
            SweepAngle = sweepAngle;
            FillBrush = fill;
            Label = student.ShortName;

            Geometry = CreateSectorGeometry(new Point(250, 250), 250, startAngle, sweepAngle);

            // Положение подписи: 65% радиуса, поворот вдоль радиуса
            double midRad = (startAngle + sweepAngle / 2.0) * Math.PI / 180.0;
            double r = 170.0;
            double cx = 250 + r * Math.Cos(midRad);
            double cy = 250 + r * Math.Sin(midRad);

            LabelX = cx - 40;  // примерная ширина подписи
            LabelY = cy - 8;   // примерная высота

            // В нижней половине разворачиваем, чтобы текст читался слева направо
            double angleDeg = startAngle + sweepAngle / 2.0;
            if (angleDeg > 90 && angleDeg < 270) angleDeg += 180;
            LabelAngle = angleDeg;
        }

        private static Geometry CreateSectorGeometry(Point center, double radius, double startDeg, double sweepDeg)
        {
            double s = startDeg * Math.PI / 180.0;
            double e = (startDeg + sweepDeg) * Math.PI / 180.0;

            var p1 = new Point(center.X + radius * Math.Cos(s), center.Y + radius * Math.Sin(s));
            var p2 = new Point(center.X + radius * Math.Cos(e), center.Y + radius * Math.Sin(e));

            var figure = new PathFigure { StartPoint = center, IsClosed = true };
            figure.Segments.Add(new LineSegment(p1, true));
            figure.Segments.Add(new ArcSegment(
                p2, new Size(radius, radius), 0,
                isLargeArc: sweepDeg > 180,
                SweepDirection.Clockwise, true));
            figure.Segments.Add(new LineSegment(center, true));

            var geo = new PathGeometry();
            geo.Figures.Add(figure);
            geo.Freeze();
            return geo;
        }
    }
}
