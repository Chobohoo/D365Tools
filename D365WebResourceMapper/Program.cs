using System;
using System.Net;
using System.Windows.Forms;
using D365WebResourceMapper.Forms;
using D365WebResourceMapper.Services;

namespace D365WebResourceMapper
{
    internal static class Program
    {
        private static ProxyService? _proxyService;

        [STAThread]
        private static void Main()
        {
            // Ensure TLS 1.2 is enabled on .NET Framework 4.8
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            var configService = new ConfigService();
            _proxyService = new ProxyService();
            var authService = new D365AuthService(configService.TokenCacheFilePath);
            var webResourceService = new D365WebResourceService(authService);

            // Safety nets to ensure Windows system proxy is restored even on unexpected exit
            Application.ApplicationExit += (s, e) => _proxyService?.Stop();
            AppDomain.CurrentDomain.ProcessExit += (s, e) => _proxyService?.Stop();
            AppDomain.CurrentDomain.UnhandledException += (s, e) => _proxyService?.Stop();
            Application.ThreadException += (s, e) =>
            {
                MessageBox.Show($"发生未处理的异常:\n{e.Exception.Message}", "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            };

            using var mainForm = new MainForm(configService, _proxyService, authService, webResourceService);
            Application.Run(mainForm);
            _proxyService.Dispose();
        }
    }
}
