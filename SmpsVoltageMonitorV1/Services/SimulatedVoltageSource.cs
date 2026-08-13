using System;
using System.Collections.Generic;

namespace SmpsVoltageMonitorV1.Services
{
    /// <summary>
    /// 실제 계측기 없이 화면을 검증하기 위한 시뮬레이터.
    /// 각 채널은 정격 전압 주변에서 미세하게 흔들리고, 주입된 외란은 시간에 따라 감쇠한다.
    /// </summary>
    public class SimulatedVoltageSource : IVoltageSource
    {
        private static readonly double[] Nominal =
        {
            24.0, 12.0,  5.0, 48.0,
            24.0, 12.0,  5.0, 48.0,
            15.0, 15.0, 30.0, 30.0,
            24.0, 24.0, 12.0,  5.0
        };

        private readonly Random _rng = new Random(20260813);
        private readonly double[] _values;
        private readonly double[] _phase;
        private readonly double[] _disturbance;
        private bool _isConnected;

        public SimulatedVoltageSource()
        {
            _values = new double[Nominal.Length];
            _phase = new double[Nominal.Length];
            _disturbance = new double[Nominal.Length];

            for (int i = 0; i < Nominal.Length; i++)
            {
                _values[i] = Nominal[i];
                _phase[i] = _rng.NextDouble() * Math.PI * 2.0;
            }
        }

        public string Name => "SIMULATOR (내부 신호 발생)";

        public int ChannelCount => Nominal.Length;

        public bool IsConnected => _isConnected;

        public IReadOnlyList<double> NominalVoltages => Nominal;

        public void Open() => _isConnected = true;

        public void Close() => _isConnected = false;

        public IReadOnlyList<double> ReadAll()
        {
            for (int i = 0; i < _values.Length; i++)
            {
                _phase[i] += 0.04 + i * 0.002;

                double ripple = Math.Sin(_phase[i]) * Nominal[i] * 0.0025;
                double noise = (_rng.NextDouble() - 0.5) * Nominal[i] * 0.0035;

                // 주입된 외란은 지수 감쇠
                _disturbance[i] *= 0.985;
                if (Math.Abs(_disturbance[i]) < 0.005) _disturbance[i] = 0.0;

                double v = Nominal[i] + ripple + noise + _disturbance[i];
                if (v < 0.0) v = 0.0;

                _values[i] = v;
            }

            return _values;
        }

        public void InjectDisturbance(int channelIndex, double magnitude)
        {
            if (channelIndex < 0 || channelIndex >= _disturbance.Length) return;
            _disturbance[channelIndex] += magnitude;
        }
    }
}
