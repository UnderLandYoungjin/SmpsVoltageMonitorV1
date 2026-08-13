using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace SmpsVoltageMonitorV1.Controls
{
    /// <summary>
    /// 실물 패널의 적색 7세그먼트 표시기를 직접 렌더링하는 컨트롤.
    /// 외부 폰트 없이 세그먼트 도형을 그리므로 배포 환경에 의존하지 않는다.
    /// 꺼진 세그먼트도 어둡게 함께 그려 실제 LED 모듈의 느낌을 살린다.
    /// </summary>
    public class SevenSegmentDisplay : Control
    {
        // 세그먼트 순서: a(상) b(우상) c(우하) d(하) e(좌하) f(좌상) g(중앙)
        private static readonly Dictionary<char, bool[]> Map = new Dictionary<char, bool[]>
        {
            ['0'] = new[] { true,  true,  true,  true,  true,  true,  false },
            ['1'] = new[] { false, true,  true,  false, false, false, false },
            ['2'] = new[] { true,  true,  false, true,  true,  false, true  },
            ['3'] = new[] { true,  true,  true,  true,  false, false, true  },
            ['4'] = new[] { false, true,  true,  false, false, true,  true  },
            ['5'] = new[] { true,  false, true,  true,  false, true,  true  },
            ['6'] = new[] { true,  false, true,  true,  true,  true,  true  },
            ['7'] = new[] { true,  true,  true,  false, false, false, false },
            ['8'] = new[] { true,  true,  true,  true,  true,  true,  true  },
            ['9'] = new[] { true,  true,  true,  true,  false, true,  true  },
            ['-'] = new[] { false, false, false, false, false, false, true  },
            ['E'] = new[] { true,  false, false, true,  true,  true,  true  },
            ['F'] = new[] { true,  false, false, false, true,  true,  true  },
            ['O'] = new[] { true,  true,  true,  true,  true,  true,  false },
            [' '] = new[] { false, false, false, false, false, false, false }
        };

        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            nameof(Value), typeof(double), typeof(SevenSegmentDisplay),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty DigitCountProperty = DependencyProperty.Register(
            nameof(DigitCount), typeof(int), typeof(SevenSegmentDisplay),
            new FrameworkPropertyMetadata(4, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty DecimalPlacesProperty = DependencyProperty.Register(
            nameof(DecimalPlaces), typeof(int), typeof(SevenSegmentDisplay),
            new FrameworkPropertyMetadata(1, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty IsOnProperty = DependencyProperty.Register(
            nameof(IsOn), typeof(bool), typeof(SevenSegmentDisplay),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>지정하면 숫자 대신 이 문자열을 표시한다(예: "----", "OFF").</summary>
        public static readonly DependencyProperty OverrideTextProperty = DependencyProperty.Register(
            nameof(OverrideText), typeof(string), typeof(SevenSegmentDisplay),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty OnBrushProperty = DependencyProperty.Register(
            nameof(OnBrush), typeof(Brush), typeof(SevenSegmentDisplay),
            new FrameworkPropertyMetadata(new SolidColorBrush(Color.FromRgb(0xFF, 0x2E, 0x1F)),
                FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty OffBrushProperty = DependencyProperty.Register(
            nameof(OffBrush), typeof(Brush), typeof(SevenSegmentDisplay),
            new FrameworkPropertyMetadata(new SolidColorBrush(Color.FromRgb(0x2A, 0x11, 0x0E)),
                FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty SkewAngleProperty = DependencyProperty.Register(
            nameof(SkewAngle), typeof(double), typeof(SevenSegmentDisplay),
            new FrameworkPropertyMetadata(-6.0, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty ThicknessRatioProperty = DependencyProperty.Register(
            nameof(ThicknessRatio), typeof(double), typeof(SevenSegmentDisplay),
            new FrameworkPropertyMetadata(0.17, FrameworkPropertyMetadataOptions.AffectsRender));

        public double Value
        {
            get => (double)GetValue(ValueProperty);
            set => SetValue(ValueProperty, value);
        }

        public int DigitCount
        {
            get => (int)GetValue(DigitCountProperty);
            set => SetValue(DigitCountProperty, value);
        }

        public int DecimalPlaces
        {
            get => (int)GetValue(DecimalPlacesProperty);
            set => SetValue(DecimalPlacesProperty, value);
        }

        public bool IsOn
        {
            get => (bool)GetValue(IsOnProperty);
            set => SetValue(IsOnProperty, value);
        }

        public string OverrideText
        {
            get => (string)GetValue(OverrideTextProperty);
            set => SetValue(OverrideTextProperty, value);
        }

        public Brush OnBrush
        {
            get => (Brush)GetValue(OnBrushProperty);
            set => SetValue(OnBrushProperty, value);
        }

        public Brush OffBrush
        {
            get => (Brush)GetValue(OffBrushProperty);
            set => SetValue(OffBrushProperty, value);
        }

        public double SkewAngle
        {
            get => (double)GetValue(SkewAngleProperty);
            set => SetValue(SkewAngleProperty, value);
        }

        public double ThicknessRatio
        {
            get => (double)GetValue(ThicknessRatioProperty);
            set => SetValue(ThicknessRatioProperty, value);
        }

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);

            double w = ActualWidth;
            double h = ActualHeight;
            if (w <= 4 || h <= 4) return;

            if (Background != null)
                dc.DrawRectangle(Background, null, new Rect(0, 0, w, h));

            int count = Math.Max(1, DigitCount);
            string text = BuildText(count);

            double padX = w * 0.06;
            double padY = h * 0.12;
            double availW = w - padX * 2;
            double availH = h - padY * 2;
            if (availW <= 0 || availH <= 0) return;

            bool hasDot = DecimalPlaces > 0 && string.IsNullOrEmpty(OverrideText);
            double gap = availW * 0.035;
            double dotW = hasDot ? availW * 0.055 : 0.0;
            double digitsW = availW - gap * (count - 1) - dotW;
            if (digitsW <= 0) return;

            double dw = digitsW / count;
            double dh = availH;
            double t = Math.Max(1.5, Math.Min(dw, dh) * ThicknessRatio);

            // 실물 표시기처럼 살짝 기울인다.
            dc.PushTransform(new SkewTransform(SkewAngle, 0, w / 2.0, h / 2.0));

            // 소수점은 마지막에서 DecimalPlaces 번째 자리 뒤에 온다.
            int dotAfterIndex = count - DecimalPlaces - 1;
            double x = padX;

            for (int i = 0; i < count; i++)
            {
                DrawDigit(dc, text[i], x, padY, dw, dh, t);
                x += dw;

                if (hasDot && i == dotAfterIndex)
                {
                    double r = t * 0.55;
                    var center = new Point(x + dotW / 2.0, padY + dh - r);
                    dc.DrawEllipse(OnBrush, null, center, r, r);
                    x += dotW;
                }

                if (i < count - 1) x += gap;
            }

            dc.Pop();
        }

        private string BuildText(int count)
        {
            string over = OverrideText;
            if (!string.IsNullOrEmpty(over))
            {
                if (over.Length > count) over = over.Substring(0, count);
                return over.ToUpperInvariant().PadLeft(count, ' ');
            }

            if (!IsOn) return new string('-', count);

            int dp = Math.Max(0, DecimalPlaces);
            double v = Value;
            bool negative = v < 0;

            string digits = Math.Abs(v).ToString("F" + dp.ToString(CultureInfo.InvariantCulture),
                                                CultureInfo.InvariantCulture)
                                .Replace(".", string.Empty);

            if (negative) digits = "-" + digits;

            // 자리수 초과 시 오버플로 표시
            if (digits.Length > count) return new string('9', count);

            return digits.PadLeft(count, ' ');
        }

        private void DrawDigit(DrawingContext dc, char c, double x, double y, double w, double h, double t)
        {
            if (!Map.TryGetValue(c, out bool[] seg))
                seg = Map[' '];

            Brush on = OnBrush;
            Brush off = OffBrush;

            double midY = y + h / 2.0;
            double left = x + t / 2.0;
            double right = x + w - t / 2.0;

            // a: 상단 수평
            DrawHorizontal(dc, seg[0] ? on : off, x, x + w, y + t / 2.0, t);
            // g: 중앙 수평
            DrawHorizontal(dc, seg[6] ? on : off, x, x + w, midY, t);
            // d: 하단 수평
            DrawHorizontal(dc, seg[3] ? on : off, x, x + w, y + h - t / 2.0, t);
            // f: 좌상 수직
            DrawVertical(dc, seg[5] ? on : off, left, y + t / 2.0, midY, t);
            // b: 우상 수직
            DrawVertical(dc, seg[1] ? on : off, right, y + t / 2.0, midY, t);
            // e: 좌하 수직
            DrawVertical(dc, seg[4] ? on : off, left, midY, y + h - t / 2.0, t);
            // c: 우하 수직
            DrawVertical(dc, seg[2] ? on : off, right, midY, y + h - t / 2.0, t);
        }

        private static void DrawHorizontal(DrawingContext dc, Brush brush, double x0, double x1, double yc, double t)
        {
            double half = t / 2.0;
            var geo = new StreamGeometry();
            using (StreamGeometryContext ctx = geo.Open())
            {
                ctx.BeginFigure(new Point(x0 + half, yc), true, true);
                ctx.LineTo(new Point(x0 + t, yc - half), true, false);
                ctx.LineTo(new Point(x1 - t, yc - half), true, false);
                ctx.LineTo(new Point(x1 - half, yc), true, false);
                ctx.LineTo(new Point(x1 - t, yc + half), true, false);
                ctx.LineTo(new Point(x0 + t, yc + half), true, false);
            }
            geo.Freeze();
            dc.DrawGeometry(brush, null, geo);
        }

        private static void DrawVertical(DrawingContext dc, Brush brush, double xc, double y0, double y1, double t)
        {
            double half = t / 2.0;
            var geo = new StreamGeometry();
            using (StreamGeometryContext ctx = geo.Open())
            {
                ctx.BeginFigure(new Point(xc, y0 + half), true, true);
                ctx.LineTo(new Point(xc + half, y0 + t), true, false);
                ctx.LineTo(new Point(xc + half, y1 - t), true, false);
                ctx.LineTo(new Point(xc, y1 - half), true, false);
                ctx.LineTo(new Point(xc - half, y1 - t), true, false);
                ctx.LineTo(new Point(xc - half, y0 + t), true, false);
            }
            geo.Freeze();
            dc.DrawGeometry(brush, null, geo);
        }
    }
}
