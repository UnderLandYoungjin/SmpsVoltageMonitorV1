using System.Windows;
using System.Windows.Threading;

namespace SmpsVoltageMonitorV1
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            DispatcherUnhandledException += OnUnhandledException;
        }

        private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            MessageBox.Show(
                "처리되지 않은 오류가 발생했습니다.\n\n" + e.Exception.Message,
                "SMPS 전압 표시기",
                MessageBoxButton.OK,
                MessageBoxImage.Error);

            e.Handled = true;
        }
    }
}
