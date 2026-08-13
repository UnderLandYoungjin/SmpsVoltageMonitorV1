using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using SmpsVoltageMonitorV1.ViewModels;

namespace SmpsVoltageMonitorV1
{
    public partial class MainWindow : Window
    {
        private readonly MainViewModel _viewModel;

        public MainWindow()
        {
            InitializeComponent();

            // 실제 장비 연결 시 여기서 ModbusVoltageSource 등으로 교체한다.
            _viewModel = new MainViewModel();
            DataContext = _viewModel;
        }

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2)
            {
                ToggleMaximize();
                return;
            }

            if (e.ButtonState == MouseButtonState.Pressed)
            {
                try
                {
                    DragMove();
                }
                catch (System.InvalidOperationException)
                {
                    // 드래그 중 버튼이 이미 떼어진 경우
                }
            }
        }

        private void ChannelCard_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement element && element.DataContext is ChannelViewModel channel)
                _viewModel.SelectedChannel = channel;
        }

        private void Minimize_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void MaximizeRestore_Click(object sender, RoutedEventArgs e)
        {
            ToggleMaximize();
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void ToggleMaximize()
        {
            WindowState = WindowState == WindowState.Maximized
                ? WindowState.Normal
                : WindowState.Maximized;
        }

        private void Window_Closed(object sender, System.EventArgs e)
        {
            _viewModel.Dispose();
        }
    }
}
