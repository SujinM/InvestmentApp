using System.Windows;
using System.Windows.Media;
using InvestmentApp.Models;

namespace InvestmentApp.Controls
{
    public class DonutChartControl : FrameworkElement
    {
        public static readonly DependencyProperty ItemsSourceProperty =
            DependencyProperty.Register(
                nameof(ItemsSource),
                typeof(IEnumerable<ChartDataPoint>),
                typeof(DonutChartControl),
                new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty CenterTitleProperty =
            DependencyProperty.Register(
                nameof(CenterTitle),
                typeof(string),
                typeof(DonutChartControl),
                new FrameworkPropertyMetadata("PORTFOLIO", FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty CenterValueProperty =
            DependencyProperty.Register(
                nameof(CenterValue),
                typeof(string),
                typeof(DonutChartControl),
                new FrameworkPropertyMetadata("", FrameworkPropertyMetadataOptions.AffectsRender));

        public IEnumerable<ChartDataPoint>? ItemsSource
        {
            get => (IEnumerable<ChartDataPoint>?)GetValue(ItemsSourceProperty);
            set => SetValue(ItemsSourceProperty, value);
        }

        public string CenterTitle
        {
            get => (string)GetValue(CenterTitleProperty);
            set => SetValue(CenterTitleProperty, value);
        }

        public string CenterValue
        {
            get => (string)GetValue(CenterValueProperty);
            set => SetValue(CenterValueProperty, value);
        }

        private static readonly BrushConverter _brushConverter = new BrushConverter();

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);

            double width = ActualWidth;
            double height = ActualHeight;
            if (width <= 20 || height <= 20) return;

            double size = Math.Min(width, height);
            Point center = new Point(width / 2.0, height / 2.0);
            double outerRadius = (size / 2.0) - 10;
            double thickness = Math.Max(18, outerRadius * 0.28);
            double midRadius = outerRadius - (thickness / 2.0);

            var items = ItemsSource?.Where(x => x.Percentage > 0).ToList() ?? new List<ChartDataPoint>();
            double totalPct = items.Sum(x => x.Percentage);

            // Background ring
            var ringBgBrush = Application.Current?.TryFindResource("BorderBrushPrimary") as Brush
                              ?? new SolidColorBrush(Color.FromRgb(38, 51, 77));
            dc.DrawEllipse(null, new Pen(ringBgBrush, thickness), center, midRadius, midRadius);

            if (items.Count > 0 && totalPct > 0)
            {
                double startAngle = -90.0; // Start at top
                double gapDegrees = items.Count > 1 ? 2.5 : 0.0;

                foreach (var item in items)
                {
                    double sweepAngle = (item.Percentage / totalPct) * 360.0;
                    double drawSweep = Math.Max(1.0, sweepAngle - gapDegrees);

                    Brush segmentBrush = GetBrush(item.AccentHex);
                    Pen segmentPen = new Pen(segmentBrush, thickness)
                    {
                        StartLineCap = PenLineCap.Flat,
                        EndLineCap = PenLineCap.Flat
                    };

                    if (drawSweep >= 359.5)
                    {
                        dc.DrawEllipse(null, segmentPen, center, midRadius, midRadius);
                    }
                    else
                    {
                        PathGeometry arcGeo = CreateArcGeometry(center, midRadius, startAngle, drawSweep);
                        dc.DrawGeometry(null, segmentPen, arcGeo);
                    }

                    startAngle += sweepAngle;
                }
            }

            // Center text
            var primaryTextBrush = Application.Current?.TryFindResource("TextPrimaryBrush") as Brush ?? Brushes.White;
            var secondaryTextBrush = Application.Current?.TryFindResource("TextSecondaryBrush") as Brush ?? Brushes.Gray;
            double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;

            if (!string.IsNullOrWhiteSpace(CenterTitle))
            {
                var titleText = new FormattedText(
                    CenterTitle,
                    System.Globalization.CultureInfo.CurrentCulture,
                    FlowDirection.LeftToRight,
                    new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal),
                    10.5,
                    secondaryTextBrush,
                    dpi);

                dc.DrawText(titleText, new Point(center.X - titleText.Width / 2.0, center.Y - titleText.Height - 2));
            }

            if (!string.IsNullOrWhiteSpace(CenterValue))
            {
                var valueText = new FormattedText(
                    CenterValue,
                    System.Globalization.CultureInfo.CurrentCulture,
                    FlowDirection.LeftToRight,
                    new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal),
                    14.5,
                    primaryTextBrush,
                    dpi);

                dc.DrawText(valueText, new Point(center.X - valueText.Width / 2.0, center.Y + 1));
            }
        }

        private static PathGeometry CreateArcGeometry(Point center, double radius, double startAngleDeg, double sweepAngleDeg)
        {
            double startRad = startAngleDeg * Math.PI / 180.0;
            double endRad = (startAngleDeg + sweepAngleDeg) * Math.PI / 180.0;

            Point startPoint = new Point(
                center.X + radius * Math.Cos(startRad),
                center.Y + radius * Math.Sin(startRad));

            Point endPoint = new Point(
                center.X + radius * Math.Cos(endRad),
                center.Y + radius * Math.Sin(endRad));

            bool isLargeArc = sweepAngleDeg > 180.0;

            var figure = new PathFigure
            {
                StartPoint = startPoint,
                IsClosed = false
            };
            figure.Segments.Add(new ArcSegment(
                endPoint,
                new Size(radius, radius),
                0,
                isLargeArc,
                SweepDirection.Clockwise,
                true));

            var geometry = new PathGeometry();
            geometry.Figures.Add(figure);
            return geometry;
        }

        private static Brush GetBrush(string hex)
        {
            try
            {
                if (_brushConverter.ConvertFromString(hex) is SolidColorBrush brush)
                    return brush;
            }
            catch
            {
            }
            return new SolidColorBrush(Color.FromRgb(59, 130, 246));
        }
    }
}
