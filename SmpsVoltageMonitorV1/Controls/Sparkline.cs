using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace SmpsVoltageMonitorV1.Controls
{
    /// <summary>
    /// 채널별 전압 추이를 그리는 초경량 트렌드 그래프.
    /// Values 에 double 배열을 새로 대입하면 다시 그린다.
    /// </summary>
    public class Sparkline : FrameworkElement
    {
        public static readonly DependencyProperty ValuesProperty = DependencyProperty.Register(
            nameof(Values), typeof(IEnumerable<double>), typeof(Sparkline),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty StrokeProperty = DependencyProperty.Register(
            nameof(Stroke), typeof(Brush), typeof(Sparkline),
            new FrameworkPropertyMetadata(new SolidColorBrush(Color.FromRgb(0x4F, 0xD1, 0xE0)),
                FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty FillProperty = DependencyProperty.Register(
            nameof(Fill), typeof(Brush), typeof(Sparkline),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty StrokeThicknessProperty = DependencyProperty.Register(
            nameof(StrokeThickness), typeof(double), typeof(Sparkline),
            new FrameworkPropertyMetadata(1.4, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty BaselineBrushProperty = DependencyProperty.Register(
            nameof(BaselineBrush), typeof(Brush), typeof(Sparkline),
            new FrameworkPropertyMetadata(new SolidColorBrush(Color.FromRgb(0x27, 0x33, 0x41)),
                FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>표시 범위. 0이면 데이터 기준 자동 스케일.</summary>
        public static readonly DependencyProperty SpanProperty = DependencyProperty.Register(
            nameof(Span), typeof(double), typeof(Sparkline),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>Span 사용 시 중심값.</summary>
        public static readonly DependencyProperty CenterProperty = DependencyProperty.Register(
            nameof(Center), typeof(double), typeof(Sparkline),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

        public IEnumerable<double> Values
        {
            get => (IEnumerable<double>)GetValue(ValuesProperty);
            set => SetValue(ValuesProperty, value);
        }

        public Brush Stroke
        {
            get => (Brush)GetValue(StrokeProperty);
            set => SetValue(StrokeProperty, value);
        }

        public Brush Fill
        {
            get => (Brush)GetValue(FillProperty);
            set => SetValue(FillProperty, value);
        }

        public double StrokeThickness
        {
            get => (double)GetValue(StrokeThicknessProperty);
            set => SetValue(StrokeThicknessProperty, value);
        }

        public Brush BaselineBrush
        {
            get => (Brush)GetValue(BaselineBrushProperty);
            set => SetValue(BaselineBrushProperty, value);
        }

        public double Span
        {
            get => (double)GetValue(SpanProperty);
            set => SetValue(SpanProperty, value);
        }

        public double Center
        {
            get => (double)GetValue(CenterProperty);
            set => SetValue(CenterProperty, value);
        }

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);

            double w = ActualWidth;
            double h = ActualHeight;
            if (w <= 2 || h <= 2) return;

            // 중앙 기준선
            if (BaselineBrush != null)
            {
                var pen = new Pen(BaselineBrush, 1.0);
                double y = Math.Round(h / 2.0) + 0.5;
                dc.DrawLine(pen, new Point(0, y), new Point(w, y));
            }

            var data = new List<double>();
            if (Values != null)
            {
                foreach (double v in Values) data.Add(v);
            }
            if (data.Count < 2) return;

            double min, max;
            if (Span > 0)
            {
                min = Center - Span / 2.0;
                max = Center + Span / 2.0;
            }
            else
            {
                min = double.MaxValue;
                max = double.MinValue;
                foreach (double v in data)
                {
                    if (v < min) min = v;
                    if (v > max) max = v;
                }
                double pad = Math.Max(0.05, (max - min) * 0.25);
                min -= pad;
                max += pad;
            }

            double range = max - min;
            if (range <= 0) range = 1.0;

            double stepX = w / (data.Count - 1);
            var points = new Point[data.Count];
            for (int i = 0; i < data.Count; i++)
            {
                double norm = (data[i] - min) / range;
                if (norm < 0) norm = 0;
                if (norm > 1) norm = 1;
                points[i] = new Point(i * stepX, h - norm * h);
            }

            if (Fill != null)
            {
                var fillGeo = new StreamGeometry();
                using (StreamGeometryContext ctx = fillGeo.Open())
                {
                    ctx.BeginFigure(new Point(points[0].X, h), true, true);
                    ctx.LineTo(points[0], true, false);
                    for (int i = 1; i < points.Length; i++) ctx.LineTo(points[i], true, false);
                    ctx.LineTo(new Point(points[points.Length - 1].X, h), true, false);
                }
                fillGeo.Freeze();
                dc.DrawGeometry(Fill, null, fillGeo);
            }

            var lineGeo = new StreamGeometry();
            using (StreamGeometryContext ctx = lineGeo.Open())
            {
                ctx.BeginFigure(points[0], false, false);
                for (int i = 1; i < points.Length; i++) ctx.LineTo(points[i], true, false);
            }
            lineGeo.Freeze();

            var linePen = new Pen(Stroke, StrokeThickness)
            {
                LineJoin = PenLineJoin.Round,
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round
            };
            dc.DrawGeometry(null, linePen, lineGeo);

            // 최신 값 표시점
            Point last = points[points.Length - 1];
            dc.DrawEllipse(Stroke, null, last, StrokeThickness * 1.6, StrokeThickness * 1.6);
        }
    }
}
