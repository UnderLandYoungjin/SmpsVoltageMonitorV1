namespace SmpsVoltageMonitorV1.Models
{
    /// <summary>채널 판정 상태.</summary>
    public enum ChannelStatus
    {
        /// <summary>메인 전원 OFF 또는 통신 없음.</summary>
        Offline = 0,
        /// <summary>설정 전압 ±경고 범위 내부.</summary>
        Normal = 1,
        /// <summary>경고 범위 초과, 이상 범위 미만.</summary>
        Warning = 2,
        /// <summary>이상 범위 초과 (부저 대상).</summary>
        Fault = 3
    }

    /// <summary>알람 이력 레벨.</summary>
    public enum AlarmLevel
    {
        Info = 0,
        Warning = 1,
        Fault = 2
    }
}
