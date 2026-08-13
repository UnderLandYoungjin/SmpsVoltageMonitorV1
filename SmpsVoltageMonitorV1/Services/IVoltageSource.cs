using System.Collections.Generic;

namespace SmpsVoltageMonitorV1.Services
{
    /// <summary>
    /// 전압 데이터 공급원. 시뮬레이터 / 실제 계측기(Modbus, Serial 등)를 동일 인터페이스로 교체할 수 있다.
    /// </summary>
    public interface IVoltageSource
    {
        /// <summary>화면 상태바에 표시할 소스 이름.</summary>
        string Name { get; }

        /// <summary>채널 수 (본 장비는 16).</summary>
        int ChannelCount { get; }

        /// <summary>연결 여부.</summary>
        bool IsConnected { get; }

        /// <summary>채널별 정격(설정) 전압. 최초 1회 세팅값 초기화에 사용.</summary>
        IReadOnlyList<double> NominalVoltages { get; }

        void Open();

        void Close();

        /// <summary>전 채널 전압을 한 번 읽는다. 길이는 ChannelCount와 같다.</summary>
        IReadOnlyList<double> ReadAll();

        /// <summary>테스트용 외란 주입 (실제 장비 구현에서는 무시해도 된다).</summary>
        void InjectDisturbance(int channelIndex, double magnitude);
    }
}
