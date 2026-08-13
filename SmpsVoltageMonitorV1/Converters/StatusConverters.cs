using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using SmpsVoltageMonitorV1.Models;

namespace SmpsVoltageMonitorV1.Converters
{
    internal static class StatusPalette
    {
        public static readonly SolidColorBrush Offline = Create(0x5A, 0x6B, 0x7C);
        public static readonly SolidColorBrush Normal = Create(0x35, 0xD0, 0x7F);
        public static readonly SolidColorBrush Warning = Create(0xFF, 0xB0, 0x2E);
        public static readonly SolidColorBrush Fault = Create(0xFF, 0x45, 0x52);

        public static readonly SolidColorBrush OfflineDim = Create(0x1C, 0x25, 0x2F);
        public static readonly SolidColorBrush NormalDim = Create(0x10, 0x33, 0x25);
        public static readonly SolidColorBrush WarningDim = Create(0x3A, 0x2A, 0x0D);
        public static readonly SolidColorBrush FaultDim = Create(0x3E, 0x14, 0x18);

        private static SolidColorBrush Create(byte r, byte g, byte b)
        {
            var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
            brush.Freeze();
            return brush;
        }

        public static SolidColorBrush Solid(ChannelStatus status)
        {
            switch (status)
            {
                case ChannelStatus.Normal: return Normal;
                case ChannelStatus.Warning: return Warning;
                case ChannelStatus.Fault: return Fault;
                default: return Offline;
            }
        }

        public static SolidColorBrush Dim(ChannelStatus status)
        {
            switch (status)
            {
                case ChannelStatus.Normal: return NormalDim;
                case ChannelStatus.Warning: return WarningDim;
                case ChannelStatus.Fault: return FaultDim;
                default: return OfflineDim;
            }
        }
    }

    /// <summary>상태 → 강조색.</summary>
    public class StatusToBrushConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var status = value is ChannelStatus s ? s : ChannelStatus.Offline;
            bool dim = string.Equals(parameter as string, "Dim", StringComparison.OrdinalIgnoreCase);
            return dim ? StatusPalette.Dim(status) : StatusPalette.Solid(status);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => Binding.DoNothing;
    }

    /// <summary>알람 레벨 → 강조색.</summary>
    public class AlarmLevelToBrushConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var level = value is AlarmLevel l ? l : AlarmLevel.Info;
            switch (level)
            {
                case AlarmLevel.Fault: return StatusPalette.Fault;
                case AlarmLevel.Warning: return StatusPalette.Warning;
                default: return StatusPalette.Normal;
            }
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => Binding.DoNothing;
    }

    /// <summary>bool 반전.</summary>
    public class InverseBooleanConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            => !(value is bool b && b);

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => !(value is bool b && b);
    }

    /// <summary>bool → Visibility (false = Collapsed).</summary>
    public class BoolToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            bool b = value is bool v && v;
            if (string.Equals(parameter as string, "Invert", StringComparison.OrdinalIgnoreCase)) b = !b;
            return b ? Visibility.Visible : Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => Binding.DoNothing;
    }

    /// <summary>null 이 아니면 Visible.</summary>
    public class NullToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            bool has = value != null;
            if (string.Equals(parameter as string, "Invert", StringComparison.OrdinalIgnoreCase)) has = !has;
            return has ? Visibility.Visible : Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => Binding.DoNothing;
    }
}
