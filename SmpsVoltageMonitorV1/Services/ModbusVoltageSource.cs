using System;
using System.Collections.Generic;

namespace SmpsVoltageMonitorV1.Services
{
    /// <summary>
    /// 실제 장비 연결용 골격 클래스.
    ///
    /// 실제 배선(RS-485 / Modbus RTU)으로 붙일 때 아래 3곳만 채우면 화면 코드는 손대지 않아도 된다.
    ///   1) Open()    : 포트 열기 + 슬레이브 접속
    ///   2) ReadAll() : 홀딩 레지스터 16워드 읽어서 스케일 적용 (예: 값/10.0 → 24.0 V)
    ///   3) Close()   : 포트 닫기
    ///
    /// 준비물
    ///   - NuGet: System.IO.Ports (SerialPort), NModbus 또는 EasyModbus
    ///   - App.xaml.cs 의 소스 생성부를 SimulatedVoltageSource → ModbusVoltageSource 로 교체
    /// </summary>
    public class ModbusVoltageSource : IVoltageSource
    {
        private readonly double[] _values;
        private readonly double[] _nominal;

        public ModbusVoltageSource(string portName, int baudRate, byte slaveId,
                                   ushort startAddress, IReadOnlyList<double> nominalVoltages)
        {
            PortName = portName;
            BaudRate = baudRate;
            SlaveId = slaveId;
            StartAddress = startAddress;

            _nominal = new double[nominalVoltages.Count];
            for (int i = 0; i < nominalVoltages.Count; i++) _nominal[i] = nominalVoltages[i];
            _values = new double[_nominal.Length];
        }

        public string PortName { get; }
        public int BaudRate { get; }
        public byte SlaveId { get; }
        public ushort StartAddress { get; }

        /// <summary>레지스터 원시값 → 전압 변환 계수. 0.1 이면 240 → 24.0 V.</summary>
        public double Scale { get; set; } = 0.1;

        public string Name => $"MODBUS RTU {PortName} @{BaudRate} (ID {SlaveId})";

        public int ChannelCount => _values.Length;

        public bool IsConnected { get; private set; }

        public IReadOnlyList<double> NominalVoltages => _nominal;

        public void Open()
        {
            // TODO: SerialPort 열고 ModbusSerialMaster 생성
            throw new NotSupportedException(
                "ModbusVoltageSource는 골격만 제공됩니다. Open()/ReadAll()/Close()를 구현한 뒤 사용하세요.");
        }

        public void Close()
        {
            IsConnected = false;
        }

        public IReadOnlyList<double> ReadAll()
        {
            // TODO: ushort[] raw = master.ReadHoldingRegisters(SlaveId, StartAddress, (ushort)ChannelCount);
            //       for (int i = 0; i < ChannelCount; i++) _values[i] = raw[i] * Scale;
            return _values;
        }

        public void InjectDisturbance(int channelIndex, double magnitude)
        {
            // 실제 장비에서는 사용하지 않음
        }
    }
}
