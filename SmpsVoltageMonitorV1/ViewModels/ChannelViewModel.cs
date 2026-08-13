using System;
using System.Collections.Generic;
using SmpsVoltageMonitorV1.Common;
using SmpsVoltageMonitorV1.Models;

namespace SmpsVoltageMonitorV1.ViewModels
{
    /// <summary>채널 상태 전이 알림 인자.</summary>
    public class ChannelStatusChangedEventArgs : EventArgs
    {
        public ChannelStatusChangedEventArgs(ChannelViewModel channel, ChannelStatus oldStatus, ChannelStatus newStatus)
        {
            Channel = channel;
            OldStatus = oldStatus;
            NewStatus = newStatus;
        }

        public ChannelViewModel Channel { get; }
        public ChannelStatus OldStatus { get; }
        public ChannelStatus NewStatus { get; }
    }

    /// <summary>SMPS 1채널.</summary>
    public class ChannelViewModel : ViewModelBase
    {
        private const int TrendLength = 72;

        private readonly Queue<double> _history = new Queue<double>();
        private double[] _trend = new double[0];

        private double _voltage;
        private double _setpoint;
        private double _warnPercent = 2.0;
        private double _faultPercent = 5.0;
        private ChannelStatus _status = ChannelStatus.Offline;
        private bool _buzzerEnabled = true;
        private bool _isSelected;
        private bool _isOnline;
        private double _peak;
        private double _valley = double.MaxValue;

        public ChannelViewModel(int number, double nominalVoltage)
        {
            Number = number;
            _setpoint = nominalVoltage;
        }

        /// <summary>패널 표기와 동일한 1부터 시작하는 채널 번호.</summary>
        public int Number { get; }

        public int ZeroBasedIndex => Number - 1;

        public string Name => "SMPS " + Number.ToString("00");

        public string ShortName => "SMPS " + Number.ToString(System.Globalization.CultureInfo.InvariantCulture);

        public event EventHandler<ChannelStatusChangedEventArgs> StatusChanged;

        public double Voltage
        {
            get => _voltage;
            private set
            {
                if (SetProperty(ref _voltage, value))
                    OnPropertyChanged(nameof(VoltageText), nameof(DeviationText), nameof(DeviationPercent), nameof(GaugeValue));
            }
        }

        public bool IsOnline
        {
            get => _isOnline;
            private set
            {
                if (SetProperty(ref _isOnline, value))
                    OnPropertyChanged(nameof(VoltageText));
            }
        }

        public ChannelStatus Status
        {
            get => _status;
            private set
            {
                if (SetProperty(ref _status, value))
                    OnPropertyChanged(nameof(StatusText), nameof(IsAlarming), nameof(IsFault));
            }
        }

        /// <summary>설정 전압.</summary>
        public double Setpoint
        {
            get => _setpoint;
            set
            {
                if (value <= 0) return;
                if (SetProperty(ref _setpoint, Math.Round(value, 2)))
                    RaiseLimitProperties();
            }
        }

        /// <summary>경고 판정 편차 (%).</summary>
        public double WarnPercent
        {
            get => _warnPercent;
            set
            {
                if (value <= 0) return;
                if (SetProperty(ref _warnPercent, Math.Round(value, 2)))
                    RaiseLimitProperties();
            }
        }

        /// <summary>이상 판정 편차 (%).</summary>
        public double FaultPercent
        {
            get => _faultPercent;
            set
            {
                if (value <= 0) return;
                if (SetProperty(ref _faultPercent, Math.Round(value, 2)))
                    RaiseLimitProperties();
            }
        }

        public double WarnLow => Setpoint * (1.0 - WarnPercent / 100.0);
        public double WarnHigh => Setpoint * (1.0 + WarnPercent / 100.0);
        public double FaultLow => Setpoint * (1.0 - FaultPercent / 100.0);
        public double FaultHigh => Setpoint * (1.0 + FaultPercent / 100.0);

        /// <summary>트렌드 그래프 표시 폭. 이상 범위의 2배를 화면에 담는다.</summary>
        public double TrendSpan => Math.Max(0.5, Setpoint * FaultPercent / 100.0 * 4.0);

        public string SetpointText => Setpoint.ToString("F1") + " V";
        public string WarnRangeText => WarnLow.ToString("F1") + " ~ " + WarnHigh.ToString("F1") + " V";
        public string FaultRangeText => FaultLow.ToString("F1") + " ~ " + FaultHigh.ToString("F1") + " V";

        /// <summary>부저 사용 여부 (실물 패널의 ON/OFF 토글).</summary>
        public bool BuzzerEnabled
        {
            get => _buzzerEnabled;
            set
            {
                if (SetProperty(ref _buzzerEnabled, value))
                    OnPropertyChanged(nameof(IsAlarming), nameof(BuzzerStateText));
            }
        }

        public string BuzzerStateText => BuzzerEnabled ? "ON" : "OFF";

        public bool IsSelected
        {
            get => _isSelected;
            set => SetProperty(ref _isSelected, value);
        }

        /// <summary>이상 상태 (부저 허용과 무관).</summary>
        public bool IsFault => Status == ChannelStatus.Fault;

        /// <summary>부저 램프 점멸 조건.</summary>
        public bool IsAlarming => BuzzerEnabled && (Status == ChannelStatus.Fault || Status == ChannelStatus.Warning);

        public string VoltageText => IsOnline ? Voltage.ToString("F1") : "---";

        public double Deviation => Voltage - Setpoint;

        public double DeviationPercent => Setpoint == 0 ? 0 : Deviation / Setpoint * 100.0;

        public string DeviationText
        {
            get
            {
                if (!IsOnline) return "-";
                double d = DeviationPercent;
                string sign = d >= 0 ? "+" : "-";
                return sign + Math.Abs(d).ToString("F2") + " %";
            }
        }

        /// <summary>0~100 게이지. 이상 판정 편차를 100으로 본다.</summary>
        public double GaugeValue
        {
            get
            {
                if (!IsOnline || FaultPercent <= 0) return 0;
                double ratio = Math.Abs(DeviationPercent) / FaultPercent * 100.0;
                if (ratio > 100) ratio = 100;
                return ratio;
            }
        }

        public string StatusText
        {
            get
            {
                switch (Status)
                {
                    case ChannelStatus.Normal: return "정상";
                    case ChannelStatus.Warning: return "경고";
                    case ChannelStatus.Fault: return "이상";
                    default: return "대기";
                }
            }
        }

        public double[] Trend
        {
            get => _trend;
            private set => SetProperty(ref _trend, value);
        }

        public string PeakText => _peak <= 0 ? "-" : _peak.ToString("F1") + " V";
        public string ValleyText => _valley == double.MaxValue ? "-" : _valley.ToString("F1") + " V";

        /// <summary>측정값 1회 반영.</summary>
        public void Update(double voltage, bool powerOn)
        {
            ChannelStatus previous = Status;

            if (!powerOn)
            {
                IsOnline = false;
                Voltage = 0;
                Status = ChannelStatus.Offline;
                if (_history.Count > 0)
                {
                    _history.Clear();
                    Trend = new double[0];
                }
                NotifyStatus(previous);
                return;
            }

            IsOnline = true;
            Voltage = voltage;

            if (voltage > _peak)
            {
                _peak = voltage;
                OnPropertyChanged(nameof(PeakText));
            }
            if (voltage < _valley)
            {
                _valley = voltage;
                OnPropertyChanged(nameof(ValleyText));
            }

            _history.Enqueue(voltage);
            while (_history.Count > TrendLength) _history.Dequeue();
            Trend = _history.ToArray();

            double absDev = Math.Abs(DeviationPercent);
            if (absDev >= FaultPercent) Status = ChannelStatus.Fault;
            else if (absDev >= WarnPercent) Status = ChannelStatus.Warning;
            else Status = ChannelStatus.Normal;

            NotifyStatus(previous);
        }

        public void ResetStatistics()
        {
            _peak = 0;
            _valley = double.MaxValue;
            _history.Clear();
            Trend = new double[0];
            OnPropertyChanged(nameof(PeakText), nameof(ValleyText));
        }

        private void NotifyStatus(ChannelStatus previous)
        {
            if (previous != Status)
                StatusChanged?.Invoke(this, new ChannelStatusChangedEventArgs(this, previous, Status));
        }

        private void RaiseLimitProperties()
        {
            OnPropertyChanged(nameof(WarnLow), nameof(WarnHigh), nameof(FaultLow), nameof(FaultHigh));
            OnPropertyChanged(nameof(SetpointText), nameof(WarnRangeText), nameof(FaultRangeText), nameof(TrendSpan));
            OnPropertyChanged(nameof(DeviationText), nameof(DeviationPercent), nameof(GaugeValue));
        }
    }
}
