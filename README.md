# SMPS 전압 표시기 — SmpsVoltageMonitorV1

<img width="1904" height="1024" alt="asvssa11" src="https://github.com/user-attachments/assets/50b62cdb-b4e7-488a-aea3-fb26efa910fd" />



실물 "SMPS 전압표시기" 패널(16채널 + 채널별 부저 + 메인 POWER)을 그대로 화면으로 옮긴
C# WPF 감시 프로그램입니다. 외부 NuGet 패키지 없이 .NET 8 WPF만으로 동작합니다.

## 실행

```
cd SmpsVoltageMonitorV1
dotnet run --project SmpsVoltageMonitorV1
```

또는 `SmpsVoltageMonitorV1.sln` 을 Visual Studio 2022(17.8 이상)에서 열고 F5.

- 요구사항: Windows 10/11, .NET 8 SDK (Desktop 워크로드)
- 처음 실행하면 좌측 **POWER** 스위치가 OFF 상태입니다. ON 하면 감시가 시작됩니다.

## 화면 구성

| 영역 | 내용 |
|---|---|
| 좌측 레일 | 메인 POWER 로커 스위치, 시스템 상태, 가동 시간, 샘플 수 |
| 중앙 | 16채널 카드 (4×4) — 7세그먼트 전압, 추이 그래프, 편차 게이지, BUZZER 램프 + ON/OFF 스위치 |
| 우측 상단 | 선택 채널 상세 — 대형 표시기, 편차/최고/최저, 설정 전압·경고·이상 편차 입력 |
| 우측 하단 | 알람 이력 (전체 확인 / 이력 지우기) |
| 커맨드 바 | 정상·경고·이상·대기 집계, 전체 부저 음소거, 전체 부저 ON/OFF, 통계 초기화, CSV 저장 |

## 판정 로직

채널별로 `설정 전압` 기준 편차(%)로 판정합니다. 기본값은 경고 2 %, 이상 5 %이며 화면에서 채널마다 변경할 수 있습니다.

- 편차 < 경고 → **정상**
- 경고 ≤ 편차 < 이상 → **경고** (램프 점멸)
- 이상 ≤ 편차 → **이상** (램프 점멸 + 부저, 해당 채널 BUZZER 스위치가 ON일 때만)

상태가 바뀌는 순간에만 알람 이력이 1건 기록됩니다. `CSV 저장`은 전 채널 스냅샷과 알람 이력을 함께 내보냅니다.

## 실제 장비 연결

지금은 `Services/SimulatedVoltageSource.cs` 가 신호를 만들어 화면을 검증합니다.
실제 계측기를 붙일 때는 `Services/ModbusVoltageSource.cs` 의 `Open()` / `ReadAll()` / `Close()` 세 곳만 채우고,
`MainWindow.xaml.cs` 에서 소스를 교체하면 화면 코드는 손대지 않습니다.

```csharp
var source = new ModbusVoltageSource("COM3", 9600, slaveId: 1, startAddress: 0,
                                     nominalVoltages: new double[] { 24, 12, 5, 48, /* … 16개 */ });
_viewModel = new MainViewModel(source);
```

필요 패키지: `System.IO.Ports`, `NModbus`(또는 EasyModbus). 폴링 주기는 `MainViewModel.PollIntervalMs`(250 ms)입니다.

## 구조

```
SmpsVoltageMonitorV1/
├─ Common/        ViewModelBase, RelayCommand
├─ Models/        ChannelStatus, AlarmLevel, AlarmEvent
├─ Services/      IVoltageSource, SimulatedVoltageSource, ModbusVoltageSource, BuzzerService
├─ Controls/      SevenSegmentDisplay (세그먼트 직접 렌더링), Sparkline
├─ Converters/    상태 → 색상 / 표시 변환
├─ ViewModels/    ChannelViewModel, MainViewModel
├─ Themes/        Theme.xaml (팔레트 + 컨트롤 스타일)
└─ MainWindow.xaml
```

`SevenSegmentDisplay` 는 폰트를 쓰지 않고 세그먼트 도형을 직접 그립니다. 꺼진 세그먼트도 어둡게 함께
그려서 실물 LED 모듈처럼 보이게 했고, 표시창에는 적색 글로우와 유리면 반사를 넣었습니다.
배포 PC에 폰트를 설치할 필요가 없습니다.

## 성능 메모

산업용 저사양 PC에서 CPU 점유가 높으면 다음을 조정하세요.

- `MainViewModel.PollIntervalMs` 를 250 → 500 ms 로
- 채널 카드의 `DropShadowEffect`(글로우) 제거 — 16개 동시 렌더링 비용이 가장 큽니다
