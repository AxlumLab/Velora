using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;

namespace netmusiconline
{
    public partial class App : Application
    {
        static App()
        {
            Velora.Compat.Win32.Win32DllImportInterceptor.Install();
        }

        [DllImport("kernel32.dll")]
        public static extern bool SetProcessWorkingSetSize(IntPtr proc, int min, int max);

        public void FulshMemor()
        {
            // if (Environment.OSVersion.Platform == PlatformID.Win32NT)
            //     SetProcessWorkingSetSize(System.Diagnostics.Process.GetCurrentProcess().Handle, -1, -1);
        }

        public App()
        {
            this.Exit += new ExitEventHandler(App_Exit);
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(20) };
            timer.Tick += (s, e) => FulshMemor();
            timer.Start();
        }

        private void App_Exit(object sender, ExitEventArgs e)
        {
            try
            {
                DirectoryInfo di = new DirectoryInfo("data");
                di.Delete(true);
                Directory.CreateDirectory("data");
            }
            catch (Exception)
            {

            }
            //throw new NotImplementedException();
        }

        private void Application_Startup(object sender, StartupEventArgs e)
        {
            
        }
    }
}
