using System;
using System.Runtime.InteropServices;
using System.Windows.Threading;

namespace SmpsVoltageMonitorV1.Services
{
    /// <summary>
    /// 부저 출력. 실제 장비에서는 PLC 출력이나 DO 카드로 대체하고,
    /// PC 단독 운전 시에는 user32.dll 의 MessageBeep 으로 경보음을 낸다.
    /// (System.Media 를 쓰지 않으므로 추가 어셈블리 참조가 필요 없다.)
    /// </summary>
    public class BuzzerService : IDisposable
    {
        // MB_ICONEXCLAMATION
        private const uint BeepType = 0x00000030;

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool MessageBeep(uint uType);

        private readonly DispatcherTimer _timer;
        private bool _active;

        public BuzzerService()
        {
            _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(900) };
            _timer.Tick += (s, e) => Beep();
        }

        /// <summary>음소거 상태.</summary>
        public bool IsMuted { get; set; }

        /// <summary>현재 경보음 출력 중인지.</summary>
        public bool IsActive => _active;

        /// <summary>경보 조건(부저 허용 채널 중 이상 발생)을 반영한다.</summary>
        public void SetAlarm(bool alarming)
        {
            bool shouldRun = alarming && !IsMuted;
            if (shouldRun == _active) return;

            _active = shouldRun;
            if (_active)
            {
                Beep();
                _timer.Start();
            }
            else
            {
                _timer.Stop();
            }
        }

        private static void Beep()
        {
            try
            {
                MessageBeep(BeepType);
            }
            catch
            {
                // 사운드 장치가 없는 산업용 PC 등에서는 무시
            }
        }

        public void Dispose()
        {
            _timer.Stop();
            _active = false;
        }
    }
}