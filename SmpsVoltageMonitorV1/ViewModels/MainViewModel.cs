using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Input;
using System.Windows.Threading;
using Microsoft.Win32;
using SmpsVoltageMonitorV1.Common;
using SmpsVoltageMonitorV1.Models;
using SmpsVoltageMonitorV1.Services;

namespace SmpsVoltageMonitorV1.ViewModels
{
    public class MainViewModel : ViewModelBase, IDisposable
    {
        private const int MaxAlarmRows = 300;

        private readonly IVoltageSource _source;
        private readonly BuzzerService _buzzer;
        private readonly DispatcherTimer _pollTimer;
        private readonly DispatcherTimer _clockTimer;

        private bool _masterPower;
        private bool _isMuted;
        private ChannelViewModel _selectedChannel;
        private DateTime _powerOnTime;
        private long _sampleCount;
        private string _clockText = string.Empty;
        private string _uptimeText = "00:00:00";
        private int _normalCount;
        private int _warningCount;
        private int _faultCount;
        private int _offlineCount;

        public MainViewModel() : this(new SimulatedVoltageSource())
        {
        }

        public MainViewModel(IVoltageSource source)
        {
            _source = source ?? throw new ArgumentNullException(nameof(source));
            _buzzer = new BuzzerService();

            Channels = new ObservableCollection<ChannelViewModel>();
            for (int i = 0; i < _source.ChannelCount; i++)
            {
                var channel = new ChannelViewModel(i + 1, _source.NominalVoltages[i]);
                channel.StatusChanged += OnChannelStatusChanged;
                Channels.Add(channel);
            }

            Alarms = new ObservableCollection<AlarmEvent>();

            TogglePowerCommand = new RelayCommand(() => MasterPower = !MasterPower);
            ToggleMuteCommand = new RelayCommand(() => IsMuted = !IsMuted);
            AcknowledgeAllCommand = new RelayCommand(AcknowledgeAll);
            ClearAlarmsCommand = new RelayCommand(ClearAlarms);
            ExportCsvCommand = new RelayCommand(ExportCsv);
            SelectChannelCommand = new RelayCommand<ChannelViewModel>(SelectChannel);
            AllBuzzersOnCommand = new RelayCommand(() => SetAllBuzzers(true));
            AllBuzzersOffCommand = new RelayCommand(() => SetAllBuzzers(false));
            InjectFaultCommand = new RelayCommand(InjectFault, () => SelectedChannel != null && MasterPower);
            ResetStatisticsCommand = new RelayCommand(ResetStatistics);

            _pollTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(PollIntervalMs) };
            _pollTimer.Tick += (s, e) => Poll();

            _clockTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _clockTimer.Tick += (s, e) => UpdateClock();
            _clockTimer.Start();
            UpdateClock();

            SelectedChannel = Channels.Count > 0 ? Channels[0] : null;
            RecomputeCounters();
        }

        public ObservableCollection<ChannelViewModel> Channels { get; }

        public ObservableCollection<AlarmEvent> Alarms { get; }

        public ICommand TogglePowerCommand { get; }
        public ICommand ToggleMuteCommand { get; }
        public ICommand AcknowledgeAllCommand { get; }
        public ICommand ClearAlarmsCommand { get; }
        public ICommand ExportCsvCommand { get; }
        public ICommand SelectChannelCommand { get; }
        public ICommand AllBuzzersOnCommand { get; }
        public ICommand AllBuzzersOffCommand { get; }
        public ICommand InjectFaultCommand { get; }
        public ICommand ResetStatisticsCommand { get; }

        public int PollIntervalMs => 250;

        public string SourceName => _source.Name;

        public string TitleText => "SMPS 전압 표시기";

        public string SubtitleText => "16 CHANNEL POWER SUPPLY VOLTAGE MONITOR";

        /// <summary>메인 POWER 스위치.</summary>
        public bool MasterPower
        {
            get => _masterPower;
            set
            {
                if (!SetProperty(ref _masterPower, value)) return;

                if (value)
                {
                    _source.Open();
                    _powerOnTime = DateTime.Now;
                    _sampleCount = 0;
                    _pollTimer.Start();
                    AddAlarm(null, AlarmLevel.Info, "메인 전원 ON — 감시 시작", 0);
                }
                else
                {
                    _pollTimer.Stop();
                    _source.Close();
                    foreach (ChannelViewModel channel in Channels) channel.Update(0, false);
                    _buzzer.SetAlarm(false);
                    AddAlarm(null, AlarmLevel.Info, "메인 전원 OFF — 감시 정지", 0);
                    RecomputeCounters();
                }

                OnPropertyChanged(nameof(PowerStateText), nameof(SystemStateText));
                (InjectFaultCommand as RelayCommand)?.RaiseCanExecuteChanged();
            }
        }

        public string PowerStateText => MasterPower ? "ON" : "OFF";

        public bool IsMuted
        {
            get => _isMuted;
            set
            {
                if (!SetProperty(ref _isMuted, value)) return;
                _buzzer.IsMuted = value;
                UpdateBuzzer();
                OnPropertyChanged(nameof(MuteStateText), nameof(BuzzerOutputEnabled));
            }
        }

        /// <summary>커맨드 바의 부저 출력 스위치 (IsMuted 반대).</summary>
        public bool BuzzerOutputEnabled
        {
            get => !IsMuted;
            set => IsMuted = !value;
        }

        public string MuteStateText => IsMuted ? "음소거" : "부저 출력";

        public ChannelViewModel SelectedChannel
        {
            get => _selectedChannel;
            set
            {
                if (_selectedChannel != null) _selectedChannel.IsSelected = false;
                if (SetProperty(ref _selectedChannel, value))
                {
                    if (_selectedChannel != null) _selectedChannel.IsSelected = true;
                    (InjectFaultCommand as RelayCommand)?.RaiseCanExecuteChanged();
                }
            }
        }

        public int NormalCount
        {
            get => _normalCount;
            private set => SetProperty(ref _normalCount, value);
        }

        public int WarningCount
        {
            get => _warningCount;
            private set => SetProperty(ref _warningCount, value);
        }

        public int FaultCount
        {
            get => _faultCount;
            private set => SetProperty(ref _faultCount, value);
        }

        public int OfflineCount
        {
            get => _offlineCount;
            private set => SetProperty(ref _offlineCount, value);
        }

        public string SystemStateText
        {
            get
            {
                if (!MasterPower) return "정지";
                if (FaultCount > 0) return "이상 발생";
                if (WarningCount > 0) return "경고";
                return "정상 운전";
            }
        }

        public string ClockText
        {
            get => _clockText;
            private set => SetProperty(ref _clockText, value);
        }

        public string UptimeText
        {
            get => _uptimeText;
            private set => SetProperty(ref _uptimeText, value);
        }

        public string SampleCountText => _sampleCount.ToString("N0", CultureInfo.CurrentCulture);

        private void Poll()
        {
            IReadOnlyList<double> values = _source.ReadAll();
            int count = Math.Min(values.Count, Channels.Count);

            for (int i = 0; i < count; i++)
                Channels[i].Update(values[i], true);

            _sampleCount++;
            OnPropertyChanged(nameof(SampleCountText));

            RecomputeCounters();
            UpdateBuzzer();
        }

        private void RecomputeCounters()
        {
            int normal = 0, warning = 0, fault = 0, offline = 0;
            foreach (ChannelViewModel channel in Channels)
            {
                switch (channel.Status)
                {
                    case ChannelStatus.Normal: normal++; break;
                    case ChannelStatus.Warning: warning++; break;
                    case ChannelStatus.Fault: fault++; break;
                    default: offline++; break;
                }
            }

            NormalCount = normal;
            WarningCount = warning;
            FaultCount = fault;
            OfflineCount = offline;
            OnPropertyChanged(nameof(SystemStateText));
        }

        private void UpdateBuzzer()
        {
            bool alarming = false;
            foreach (ChannelViewModel channel in Channels)
            {
                if (channel.BuzzerEnabled && channel.Status == ChannelStatus.Fault)
                {
                    alarming = true;
                    break;
                }
            }
            _buzzer.SetAlarm(alarming);
        }

        private void OnChannelStatusChanged(object sender, ChannelStatusChangedEventArgs e)
        {
            if (e.NewStatus == ChannelStatus.Offline || e.OldStatus == ChannelStatus.Offline)
                return; // 전원 ON/OFF 전이는 이력에 남기지 않는다

            switch (e.NewStatus)
            {
                case ChannelStatus.Fault:
                    AddAlarm(e.Channel, AlarmLevel.Fault,
                        "이상 전압 — 설정 " + e.Channel.Setpoint.ToString("F1") + " V 대비 " + e.Channel.DeviationText,
                        e.Channel.Voltage);
                    break;
                case ChannelStatus.Warning:
                    AddAlarm(e.Channel, AlarmLevel.Warning,
                        "경고 범위 진입 — " + e.Channel.DeviationText,
                        e.Channel.Voltage);
                    break;
                case ChannelStatus.Normal:
                    if (e.OldStatus == ChannelStatus.Fault || e.OldStatus == ChannelStatus.Warning)
                        AddAlarm(e.Channel, AlarmLevel.Info, "정상 복귀", e.Channel.Voltage);
                    break;
            }
        }

        private void AddAlarm(ChannelViewModel channel, AlarmLevel level, string message, double voltage)
        {
            string name = channel == null ? "SYSTEM" : channel.Name;
            Alarms.Insert(0, new AlarmEvent(DateTime.Now, name, level, message, voltage));
            while (Alarms.Count > MaxAlarmRows) Alarms.RemoveAt(Alarms.Count - 1);
        }

        private void AcknowledgeAll()
        {
            foreach (AlarmEvent alarm in Alarms) alarm.Acknowledged = true;
        }

        private void ClearAlarms() => Alarms.Clear();

        private void SelectChannel(ChannelViewModel channel)
        {
            if (channel != null) SelectedChannel = channel;
        }

        private void SetAllBuzzers(bool enabled)
        {
            foreach (ChannelViewModel channel in Channels) channel.BuzzerEnabled = enabled;
            UpdateBuzzer();
        }

        private void InjectFault()
        {
            ChannelViewModel target = SelectedChannel;
            if (target == null) return;

            double magnitude = target.Setpoint * 0.09;
            _source.InjectDisturbance(target.ZeroBasedIndex, magnitude);
        }

        private void ResetStatistics()
        {
            foreach (ChannelViewModel channel in Channels) channel.ResetStatistics();
            _sampleCount = 0;
            OnPropertyChanged(nameof(SampleCountText));
        }

        private void UpdateClock()
        {
            DateTime now = DateTime.Now;
            ClockText = now.ToString("yyyy-MM-dd  HH:mm:ss");

            if (MasterPower)
            {
                TimeSpan up = now - _powerOnTime;
                UptimeText = ((int)up.TotalHours).ToString("00") + up.ToString(@"\:mm\:ss");
            }
            else
            {
                UptimeText = "00:00:00";
            }
        }

        private void ExportCsv()
        {
            var dialog = new SaveFileDialog
            {
                Filter = "CSV 파일 (*.csv)|*.csv",
                FileName = "SMPS_Report_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".csv",
                Title = "측정 결과 저장"
            };

            if (dialog.ShowDialog() != true) return;

            var sb = new StringBuilder();
            sb.AppendLine("SMPS 전압 표시기 리포트," + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine("데이터 소스," + _source.Name);
            sb.AppendLine();
            sb.AppendLine("채널,설정전압(V),측정전압(V),편차(%),경고범위(V),이상범위(V),부저,상태");

            foreach (ChannelViewModel c in Channels)
            {
                sb.Append(c.Name).Append(',')
                  .Append(c.Setpoint.ToString("F2")).Append(',')
                  .Append(c.IsOnline ? c.Voltage.ToString("F2") : string.Empty).Append(',')
                  .Append(c.IsOnline ? c.DeviationPercent.ToString("F2") : string.Empty).Append(',')
                  .Append(c.WarnLow.ToString("F2")).Append(" ~ ").Append(c.WarnHigh.ToString("F2")).Append(',')
                  .Append(c.FaultLow.ToString("F2")).Append(" ~ ").Append(c.FaultHigh.ToString("F2")).Append(',')
                  .Append(c.BuzzerEnabled ? "ON" : "OFF").Append(',')
                  .Append(c.StatusText)
                  .AppendLine();
            }

            sb.AppendLine();
            sb.AppendLine("발생시각,채널,레벨,전압(V),내용");
            foreach (AlarmEvent a in Alarms)
            {
                sb.Append(a.DateTimeText).Append(',')
                  .Append(a.ChannelName).Append(',')
                  .Append(a.LevelText).Append(',')
                  .Append(a.Voltage.ToString("F2")).Append(',')
                  .Append('"').Append(a.Message.Replace("\"", "\"\"")).Append('"')
                  .AppendLine();
            }

            File.WriteAllText(dialog.FileName, sb.ToString(), new UTF8Encoding(true));
            AddAlarm(null, AlarmLevel.Info, "리포트 저장 — " + Path.GetFileName(dialog.FileName), 0);
        }

        public void Dispose()
        {
            _pollTimer.Stop();
            _clockTimer.Stop();
            _buzzer.Dispose();
            if (_source.IsConnected) _source.Close();
        }
    }
}
