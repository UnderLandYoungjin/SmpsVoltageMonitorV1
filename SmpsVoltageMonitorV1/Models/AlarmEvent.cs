using System;
using SmpsVoltageMonitorV1.Common;

namespace SmpsVoltageMonitorV1.Models
{
    /// <summary>알람 이력 1건.</summary>
    public class AlarmEvent : ViewModelBase
    {
        private bool _acknowledged;

        public AlarmEvent(DateTime time, string channelName, AlarmLevel level, string message, double voltage)
        {
            Time = time;
            ChannelName = channelName;
            Level = level;
            Message = message;
            Voltage = voltage;
        }

        public DateTime Time { get; }
        public string ChannelName { get; }
        public AlarmLevel Level { get; }
        public string Message { get; }
        public double Voltage { get; }

        public string TimeText => Time.ToString("HH:mm:ss");
        public string DateTimeText => Time.ToString("yyyy-MM-dd HH:mm:ss");
        public string VoltageText => Voltage.ToString("F1") + " V";

        public string LevelText
        {
            get
            {
                switch (Level)
                {
                    case AlarmLevel.Fault: return "이상";
                    case AlarmLevel.Warning: return "경고";
                    default: return "정보";
                }
            }
        }

        public bool Acknowledged
        {
            get => _acknowledged;
            set => SetProperty(ref _acknowledged, value);
        }
    }
}
