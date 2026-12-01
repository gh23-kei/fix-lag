using System;
using System.Threading;
using System.Windows.Forms;

namespace RobloxTurboFix
{
    internal static class Program
    {
        private static Mutex _singleInstanceMutex;

        [STAThread]
        static void Main()
        {
            bool createdNew;
            _singleInstanceMutex = new Mutex(true, "Global\\RobloxTurboFix_Pro_Instance", out createdNew);
            if (!createdNew)
            {
                MessageBox.Show(
                    "Roblox TurboFix Pro đang chạy rồi (hãy kiểm tra thanh tác vụ hoặc khay hệ thống ở góc phải dưới màn hình).",
                    "Roblox TurboFix Pro",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            try { NativeInterop.SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ApplicationExit += OnAppExit;
            Application.Run(new MainForm());
        }

        private static void OnAppExit(object sender, EventArgs e)
        {
            MemoryAndProcessOptimizer.ReleaseTimerResolutionIfActive();
            if (_singleInstanceMutex != null)
            {
                try { _singleInstanceMutex.ReleaseMutex(); } catch { }
                try { _singleInstanceMutex.Dispose(); } catch { }
            }
        }
    }
}
