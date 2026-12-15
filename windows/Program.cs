using System;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Threading;

[assembly: AssemblyTitle("TeleArchive Native")]
[assembly: AssemblyProduct("TeleArchive Native")]
[assembly: AssemblyVersion("1.9.5.0")]
[assembly: AssemblyFileVersion("1.9.5.0")]

namespace TeleArchiveNative
{
    internal static class Program
    {
        public const string Version = "1.9.5";

        [STAThread]
        public static void Main(string[] args)
        {
            if (args != null && args.Length > 0 && args[0] == "--check-audio")
            {
                AudioDiagnostics.Run(args.Length > 1 ? args[1] : "");
                return;
            }
            bool created;
            using (Mutex mutex = new Mutex(true, "Local\\TeleArchiveDesktop.SingleInstance", out created))
            {
                if (!created)
                {
                    MessageBox.Show("TeleArchive Native уже запущен.", "TeleArchive Native", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                Application application = new Application();
                application.ShutdownMode = ShutdownMode.OnMainWindowClose;
                application.DispatcherUnhandledException += UnhandledException;
                MainWindow window = new MainWindow();
                application.Run(window);
                GC.KeepAlive(mutex);
            }
        }

        private static void UnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            MessageBox.Show("Произошла ошибка:\n\n" + e.Exception.Message, "TeleArchive Native", MessageBoxButton.OK, MessageBoxImage.Error);
            e.Handled = true;
        }
    }
}
