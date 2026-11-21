using System.Globalization;
using System.Windows;
using System.Windows.Media;
using InvestmentApp.Models;

namespace InvestmentApp.Controls
{
    /// <summary>
    /// Renders a dual-series comparison & area growth curve (Invested Principal vs Current Market Value)
    /// across portfolio timeline points using vector WPF DrawingContext.
    /// </summary>
    public class TrendLineChartControl : FrameworkElement
    {
        public static readonly DependencyProperty ItemsSourceProperty =
            DependencyProperty.Register(
                nameof(ItemsSource),
                typeof(IEnumerable<ChartDataPoint>),
                typeof(TrendLineChartControl),
                new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        public IEnumerable<ChartDataPoint>? ItemsSource
        {
            get => (IEnumerable<ChartDataPoint>?)GetValue(ItemsSourceProperty);
            set => SetValue(ItemsSourceProperty, value);
        }

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);

            double width = ActualWidth;
            double height = ActualHeight;
            if (width <= 60 || height <= 60) return;

            var points = ItemsSource?.ToList() ?? new List<ChartDataPoint>();
            var borderBrush = Application.Current?.TryFindResource("BorderBrushPrimary") as Brush
                              ?? new SolidColorBrush(Color.FromRgb(38, 51, 77));
            var textSecondary = Application.Current?.TryFindResource("TextSecondaryBrush") as Brush
                                ?? new SolidColorBrush(Color.FromRgb(148, 163, 184));
            var textPrimary = Application.Current?.TryFindResource("TextPrimaryBrush") as Brush
                              ?? Brushes.White;
            double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;

            double leftPad = 18;
            double rightPad = 18;
            double topPad = 24;
            double bottomPad = 32;
            double plotWidth = width - leftPad - rightPad;
            double plotHeight = height - topPad - bottomPad;

            if (plotWidth <= 10 || plotHeight <= 10) return;

            // Draw horizontal gridlines
            Pen gridPen = new Pen(borderBrush, 1) { DashStyle = DashStyles.Dot };
            for (int i = 0; i <= 3; i++)
            {
                double y = topPad + (plotHeight * i / 3.0);
                dc.DrawLine(gridPen, new Point(leftPad, y), new Point(width - rightPad, y));
            }

            if (points.Count == 0)
            {
                var emptyText = new FormattedText(
                    "Add investment entries to visualize cumulative growth curve",
                    CultureInfo.CurrentCulture,
                    FlowDirection.LeftToRight,
                    new Typeface("Segoe UI"),
                    12,
                    textSecondary,
                    dpi);
                dc.DrawText(emptyText, new Point((width - emptyText.Width) / 2, (height - emptyText.Height) / 2));
                return;
            }

            double maxVal = (double)points.Max(p => Math.Max(p.Value, p.SecondaryValue));
            if (maxVal <= 0) maxVal = 100;
            maxVal *= 1.12; // Headroom

            int count = points.Count;
            double stepX = count > 1 ? plotWidth / (count - 1) : 0;

            var currentValCoords = new List<Point>();
            var investedCoords = new List<Point>();

            for (int i = 0; i < count; i++)
            {
                double x = count > 1 ? leftPad + i * stepX : leftPad + plotWidth / 2.0;
                double yCurrent = topPad + plotHeight - (((double)points[i].Value / maxVal) * plotHeight);
                double yInvested = topPad + plotHeight - (((double)points[i].SecondaryValue / maxVal) * plotHeight);

                currentValCoords.Add(new Point(x, yCurrent));
                investedCoords.Add(new Point(x, yInvested));
            }

            // Draw shaded area under Current Value curve
            if (currentValCoords.Count > 1)
            {
                var areaFigure = new PathFigure { StartPoint = new Point(currentValCoords[0].X, topPad + plotHeight), IsClosed = true };
                foreach (var pt in currentValCoords)
                    areaFigure.Segments.Add(new LineSegment(pt, true));
                areaFigure.Segments.Add(new LineSegment(new Point(currentValCoords[currentValCoords.Count - 1].X, topPad + plotHeight), true));

                var areaGeo = new PathGeometry();
                areaGeo.Figures.Add(areaFigure);

                var areaGradient = new LinearGradientBrush(
                    Color.FromArgb(85, 59, 130, 246),
                    Color.FromArgb(5, 59, 130, 246),
                    new Point(0, 0),
                    new Point(0, 1));
                dc.DrawGeometry(areaGradient, null, areaGeo);

                // Invested line (dashed slate/amber)
                var investedGeo = BuildLineGeometry(investedCoords);
                var investedPen = new Pen(new SolidColorBrush(Color.FromRgb(148, 163, 184)), 2.0)
                {
                    DashStyle = DashStyles.Dash
                };
                dc.DrawGeometry(null, investedPen, investedGeo);

                // Current value line (solid electric blue)
                var currentGeo = BuildLineGeometry(currentValCoords);
                var currentPen = new Pen(new SolidColorBrush(Color.FromRgb(59, 130, 246)), 2.8);
                dc.DrawGeometry(null, currentPen, currentGeo);
            }

            // Draw nodes & labels
            var nodeFill = new SolidColorBrush(Color.FromRgb(59, 130, 246));
            var investedNodeFill = new SolidColorBrush(Color.FromRgb(148, 163, 184));
            var nodeOutline = new Pen(Brushes.White, 1.5);

            for (int i = 0; i < count; i++)
            {
                Point ptCur = currentValCoords[i];
                Point ptInv = investedCoords[i];

                dc.DrawEllipse(investedNodeFill, null, ptInv, 3.5, 3.5);
                dc.DrawEllipse(nodeFill, nodeOutline, ptCur, 4.8, 4.8);

                // X-axis ticker/date label
                var lbl = new FormattedText(
                    points[i].Label,
                    CultureInfo.CurrentCulture,
                    FlowDirection.LeftToRight,
                    new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal),
                    10.5,
                    textSecondary,
                    dpi);
                dc.DrawText(lbl, new Point(ptCur.X - lbl.Width / 2.0, topPad + plotHeight + 8));

                // Value label above point
                if (!string.IsNullOrWhiteSpace(points[i].FormattedValue))
                {
                    var valLbl = new FormattedText(
                        points[i].FormattedValue,
                        CultureInfo.CurrentCulture,
                        FlowDirection.LeftToRight,
                        new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal),
                        10.0,
                        textPrimary,
                        dpi);
                    dc.DrawText(valLbl, new Point(ptCur.X - valLbl.Width / 2.0, Math.Max(2, ptCur.Y - 18)));
                }
            }
        }

        private static PathGeometry BuildLineGeometry(List<Point> pts)
        {
            var fig = new PathFigure { StartPoint = pts[0], IsClosed = false };
            for (int i = 1; i < pts.Count; i++)
            {
                fig.Segments.Add(new LineSegment(pts[i], true));
            }
            var geo = new PathGeometry();
            geo.Figures.Add(fig);
            return geo;
        }
    }
}
