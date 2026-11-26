using System;
using System.Windows;
using System.Windows.Media;

namespace Modern.Lab.Controls.Wpf.Selection
{
    /// <summary>
    /// 원형 메뉴(<see cref="ModernRadialMenuControl"/>)의 고리 계산 — 각도는 위쪽이 0도이고 시계 방향으로 늘어난다(2026-11-26).
    /// 화면 요소를 모르는 순수 계산이라 고리 그리기와 따로 둔다.
    /// </summary>
    internal static class RadialMenuLayout
    {
        /// <summary>중심에서 <paramref name="radius"/> 만큼 <paramref name="degrees"/> 방향의 점.</summary>
        internal static Point PointAt(Point center, double radius, double degrees)
        {
            double radians = (degrees - 90d) * Math.PI / 180d;

            return new Point(center.X + (radius * Math.Cos(radians)), center.Y + (radius * Math.Sin(radians)));
        }

        /// <summary>
        /// 두 반지름 사이의 부채꼴 고리 조각. <paramref name="sweep"/> 가 360도 이상이면 온 고리를 두 반원으로 나눠 그린다
        /// (호 하나로 360도를 그리면 시작점과 끝점이 같아 아무것도 그려지지 않는다).
        /// </summary>
        internal static Geometry Sector(Point center, double inner, double outer, double start, double sweep)
        {
            if (sweep >= 359.99d)
            {
                GeometryGroup ring = new GeometryGroup();
                ring.FillRule = FillRule.EvenOdd;
                ring.Children.Add(new EllipseGeometry(center, outer, outer));
                ring.Children.Add(new EllipseGeometry(center, inner, inner));
                ring.Freeze();
                return ring;
            }

            double end = start + sweep;
            bool large = sweep > 180d;
            StreamGeometry geometry = new StreamGeometry();

            using (StreamGeometryContext context = geometry.Open())
            {
                context.BeginFigure(PointAt(center, inner, start), true, true);
                context.LineTo(PointAt(center, outer, start), true, true);
                context.ArcTo(PointAt(center, outer, end), new Size(outer, outer), 0d, large, SweepDirection.Clockwise, true, true);
                context.LineTo(PointAt(center, inner, end), true, true);
                context.ArcTo(PointAt(center, inner, start), new Size(inner, inner), 0d, large, SweepDirection.Counterclockwise, true, true);
            }

            geometry.Freeze();
            return geometry;
        }

        /// <summary>
        /// 안쪽 고리의 조각 하나의 각도 — 조각 수로 원을 똑같이 나누고 첫 조각의 가운데가 위쪽에 온다.
        /// </summary>
        internal static double FirstRingStep(int count)
        {
            return count <= 0 ? 360d : 360d / count;
        }

        /// <summary>
        /// 바깥 고리의 조각 하나의 각도 — 기본 각도로 늘어놓되 한 바퀴를 넘으면 원을 똑같이 나눈다.
        /// </summary>
        internal static double OuterRingStep(int count, double step)
        {
            if (count <= 0)
            {
                return step;
            }

            return count * step > 360d ? 360d / count : step;
        }

        /// <summary>
        /// 고리 셋의 바깥 반지름에 맞춘 축척 — 쓸 수 있는 반지름(짧은 변의 절반에서 여백을 뺀 값)이 모자라면 1보다 작아진다.
        /// </summary>
        internal static double FitScale(Size area, double outerRadius, double margin)
        {
            if (outerRadius <= 0d)
            {
                return 1d;
            }

            double available = (Math.Min(area.Width, area.Height) / 2d) - margin;

            return Math.Min(1d, available / outerRadius);
        }

        /// <summary>
        /// 원이 영역 안에 들도록 중심을 민다 — 바라는 중심이 없거나 영역 밖이면 영역 가운데다.
        /// </summary>
        internal static Point ClampCenter(Size area, Point desired, double radius, double margin)
        {
            Point middle = new Point(area.Width / 2d, area.Height / 2d);

            if (double.IsNaN(desired.X) || double.IsNaN(desired.Y)
                    || desired.X < 0d || desired.Y < 0d || desired.X > area.Width || desired.Y > area.Height)
            {
                desired = middle;
            }

            return new Point(
                    Clamp(desired.X, margin + radius, area.Width - margin - radius, middle.X),
                    Clamp(desired.Y, margin + radius, area.Height - margin - radius, middle.Y));
        }

        private static double Clamp(double value, double low, double high, double fallback)
        {
            if (low > high)
            {
                return fallback;
            }

            return Math.Max(low, Math.Min(high, value));
        }
    }
}
