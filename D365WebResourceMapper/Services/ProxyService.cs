using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using D365WebResourceMapper.Models;
using Microsoft.Win32;
using Titanium.Web.Proxy;
using Titanium.Web.Proxy.EventArguments;
using Titanium.Web.Proxy.Http;
using Titanium.Web.Proxy.Models;

namespace D365WebResourceMapper.Services
{
    public class MappingHitEventArgs : EventArgs
    {
        public MappingItem Item { get; }
        public string RequestUrl { get; }

        public MappingHitEventArgs(MappingItem item, string requestUrl)
        {
            Item = item;
            RequestUrl = requestUrl;
        }
    }

    public class ProxyService : IDisposable
    {
        private static readonly Regex WebResourcePathRegex = new Regex(
            @"/WebResources/(?<name>[^?#]+)",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Dictionary<string, string> MimeTypes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { ".js", "application/javascript; charset=utf-8" },
            { ".mjs", "application/javascript; charset=utf-8" },
            { ".html", "text/html; charset=utf-8" },
            { ".htm", "text/html; charset=utf-8" },
            { ".css", "text/css; charset=utf-8" },
            { ".json", "application/json; charset=utf-8" },
            { ".xml", "application/xml; charset=utf-8" },
            { ".xsl", "application/xml; charset=utf-8" },
            { ".xslt", "application/xml; charset=utf-8" },
            { ".svg", "image/svg+xml" },
            { ".png", "image/png" },
            { ".jpg", "image/jpeg" },
            { ".jpeg", "image/jpeg" },
            { ".gif", "image/gif" },
            { ".ico", "image/x-icon" },
            { ".webp", "image/webp" },
            { ".woff", "font/woff" },
            { ".woff2", "font/woff2" },
            { ".ttf", "font/ttf" },
            { ".resx", "application/xml; charset=utf-8" },
            { ".txt", "text/plain; charset=utf-8" },
            { ".map", "application/json; charset=utf-8" }
        };

        private readonly object _syncLock = new object();
        private ProxyServer? _proxyServer;
        private ExplicitProxyEndPoint? _explicitEndPoint;
        private Dictionary<string, MappingItem> _activeMappings = new Dictionary<string, MappingItem>(StringComparer.OrdinalIgnoreCase);
        private List<Regex> _hostMatchers = new List<Regex>();

        private bool _hadPreviousProxy;
        private string? _previousProxyServer;

        public bool IsRunning { get; private set; }
        public int CurrentPort { get; private set; }

        public event EventHandler<MappingHitEventArgs>? MappingHit;
        public event EventHandler<string>? LogMessage;

        public void UpdateMappings(IEnumerable<MappingItem> mappings)
        {
            var dict = new Dictionary<string, MappingItem>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in mappings)
            {
                if (!item.Enabled)
                {
                    continue;
                }

                var key = item.NormalizedWebResourceName();
                if (!string.IsNullOrWhiteSpace(key) && !dict.ContainsKey(key))
                {
                    dict[key] = item;
                }
            }

            lock (_syncLock)
            {
                _activeMappings = dict;
            }
        }

        public void UpdateTargetHosts(string targetHostPatterns, string? d365Url)
        {
            BuildHostMatchers(targetHostPatterns, d365Url);
        }

        public void Start(int port, string targetHostPatterns, string? d365Url, IEnumerable<MappingItem> mappings)
        {
            if (IsRunning)
            {
                return;
            }

            UpdateMappings(mappings);
            BuildHostMatchers(targetHostPatterns, d365Url);

            _proxyServer = new ProxyServer();
            ConfigureUpstreamProxyIfPresent(_proxyServer, port);

            _proxyServer.CertificateManager.EnsureRootCertificate();
            _proxyServer.CertificateManager.TrustRootCertificate(false);

            _proxyServer.BeforeRequest += OnBeforeRequest;

            _explicitEndPoint = new ExplicitProxyEndPoint(IPAddress.Loopback, port, true);
            _explicitEndPoint.BeforeTunnelConnectRequest += OnBeforeTunnelConnectRequest;

            _proxyServer.AddEndPoint(_explicitEndPoint);
            _proxyServer.Start();

            _proxyServer.SetAsSystemHttpProxy(_explicitEndPoint);
            _proxyServer.SetAsSystemHttpsProxy(_explicitEndPoint);

            CurrentPort = port;
            IsRunning = true;
            Log(L.T(
                $"本地映射代理已启动 (127.0.0.1:{port})，已接管系统代理。请在浏览器中按 Ctrl+Shift+R 强制刷新（或 F12 勾选 Bypass for network）。",
                $"Local proxy started (127.0.0.1:{port}) and system proxy enabled. Press Ctrl+Shift+R in browser (with Service Worker 'Bypass for network' checked)."));
        }

        public void Stop()
        {
            if (!IsRunning && _proxyServer == null)
            {
                return;
            }

            try
            {
                if (_proxyServer != null)
                {
                    try
                    {
                        _proxyServer.DisableAllSystemProxies();
                    }
                    catch
                    {
                        // Ignore errors during cleanup
                    }

                    RestorePreviousSystemProxy();

                    if (_explicitEndPoint != null)
                    {
                        _explicitEndPoint.BeforeTunnelConnectRequest -= OnBeforeTunnelConnectRequest;
                    }

                    _proxyServer.BeforeRequest -= OnBeforeRequest;

                    if (_proxyServer.ProxyRunning)
                    {
                        _proxyServer.Stop();
                    }

                    _proxyServer.Dispose();
                }
            }
            finally
            {
                _explicitEndPoint = null;
                _proxyServer = null;
                IsRunning = false;
                Log(L.T("本地映射代理已停止，系统代理已恢复原样。", "Local proxy stopped and system proxy restored."));
            }
        }

        private void ConfigureUpstreamProxyIfPresent(ProxyServer proxyServer, int ourPort)
        {
            _hadPreviousProxy = false;
            _previousProxyServer = null;

            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Internet Settings");
                if (key == null)
                {
                    return;
                }

                var enabled = Convert.ToInt32(key.GetValue("ProxyEnable", 0)) == 1;
                var server = key.GetValue("ProxyServer")?.ToString()?.Trim();
                if (!enabled || string.IsNullOrWhiteSpace(server))
                {
                    return;
                }

                if (server!.IndexOf($"127.0.0.1:{ourPort}", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    server.IndexOf($"localhost:{ourPort}", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return;
                }

                _hadPreviousProxy = true;
                _previousProxyServer = server;

                if (TryParseProxyEndpoint(server, out var host, out var port))
                {
                    proxyServer.UpStreamHttpProxy = new ExternalProxy(host, port);
                    proxyServer.UpStreamHttpsProxy = new ExternalProxy(host, port);
                    Log(L.T(
                        $"检测到已有系统代理 ({host}:{port})，已自动配置为上游链式转发。",
                        $"Detected existing system proxy ({host}:{port}); configured upstream chaining automatically."));
                }
            }
            catch
            {
                // Non-fatal
            }
        }

        private void RestorePreviousSystemProxy()
        {
            if (!_hadPreviousProxy || string.IsNullOrWhiteSpace(_previousProxyServer))
            {
                return;
            }

            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Internet Settings", writable: true);
                if (key != null)
                {
                    key.SetValue("ProxyEnable", 1, RegistryValueKind.DWord);
                    key.SetValue("ProxyServer", _previousProxyServer!, RegistryValueKind.String);
                }
            }
            catch
            {
                // Non-fatal
            }
            finally
            {
                _hadPreviousProxy = false;
                _previousProxyServer = null;
            }
        }

        private static bool TryParseProxyEndpoint(string proxyServer, out string host, out int port)
        {
            host = string.Empty;
            port = 0;

            // Handle formats like "127.0.0.1:10809" or "http=127.0.0.1:10809;https=127.0.0.1:10809"
            var candidate = proxyServer;
            if (candidate.Contains("="))
            {
                var parts = candidate.Split(';');
                var httpsPart = parts.FirstOrDefault(p => p.TrimStart().StartsWith("https=", StringComparison.OrdinalIgnoreCase))
                                ?? parts.FirstOrDefault(p => p.TrimStart().StartsWith("http=", StringComparison.OrdinalIgnoreCase))
                                ?? parts.FirstOrDefault();
                if (httpsPart != null && httpsPart.Contains("="))
                {
                    candidate = httpsPart.Substring(httpsPart.IndexOf('=') + 1).Trim();
                }
            }

            candidate = candidate.Replace("http://", string.Empty).Replace("https://", string.Empty).Trim();
            var colonIndex = candidate.LastIndexOf(':');
            if (colonIndex <= 0)
            {
                return false;
            }

            host = candidate.Substring(0, colonIndex);
            return int.TryParse(candidate.Substring(colonIndex + 1), out port) && port > 0 && port <= 65535;
        }

        private void BuildHostMatchers(string targetHostPatterns, string? d365Url)
        {
            var patterns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (!string.IsNullOrWhiteSpace(targetHostPatterns))
            {
                foreach (var raw in targetHostPatterns.Split(new[] { ';', ',', ' ' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    patterns.Add(raw.Trim());
                }
            }

            if (!string.IsNullOrWhiteSpace(d365Url) && Uri.TryCreate(d365Url!.Trim(), UriKind.Absolute, out var uri))
            {
                patterns.Add(uri.Host);
            }

            if (patterns.Count == 0)
            {
                patterns.Add("*.dynamics.com");
            }

            var matchers = patterns.Select(WildcardToRegex).ToList();
            lock (_syncLock)
            {
                _hostMatchers = matchers;
            }
        }

        private static Regex WildcardToRegex(string pattern)
        {
            var escaped = Regex.Escape(pattern).Replace(@"\*", ".*");
            return new Regex($"^{escaped}$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        }

        private bool IsTargetHost(string host)
        {
            if (string.IsNullOrWhiteSpace(host))
            {
                return false;
            }

            List<Regex> matchers;
            lock (_syncLock)
            {
                matchers = _hostMatchers;
            }

            return matchers.Any(m => m.IsMatch(host));
        }

        private Task OnBeforeTunnelConnectRequest(object sender, TunnelConnectSessionEventArgs e)
        {
            var host = e.HttpClient.Request.RequestUri?.Host ?? string.Empty;
            e.DecryptSsl = IsTargetHost(host);
            return Task.CompletedTask;
        }

        private Task OnBeforeRequest(object sender, SessionEventArgs e)
        {
            var request = e.HttpClient.Request;
            if (!string.Equals(request.Method, "GET", StringComparison.OrdinalIgnoreCase))
            {
                return Task.CompletedTask;
            }

            var url = request.Url;
            if (string.IsNullOrWhiteSpace(url))
            {
                url = request.RequestUri?.AbsoluteUri;
            }

            if (string.IsNullOrWhiteSpace(url))
            {
                return Task.CompletedTask;
            }

            var match = WebResourcePathRegex.Match(url!);
            if (!match.Success)
            {
                return Task.CompletedTask;
            }

            var resourceName = Regex.Replace(
                Uri.UnescapeDataString(match.Groups["name"].Value).TrimStart('/'),
                "/{2,}",
                "/");

            MappingItem? mapping;
            lock (_syncLock)
            {
                _activeMappings.TryGetValue(resourceName, out mapping);
            }

            if (mapping == null)
            {
                return Task.CompletedTask;
            }

            if (string.IsNullOrWhiteSpace(mapping.LocalFilePath) || !File.Exists(mapping.LocalFilePath))
            {
                Log(L.T(
                    $"[警告] 命中 {resourceName}，但本地文件不存在: {mapping.LocalFilePath}",
                    $"[Warning] Matched {resourceName}, but local file not found: {mapping.LocalFilePath}"));
                return Task.CompletedTask;
            }

            try
            {
                var content = File.ReadAllBytes(mapping.LocalFilePath);
                var ext = Path.GetExtension(mapping.LocalFilePath);
                var contentType = MimeTypes.TryGetValue(ext, out var mime)
                    ? mime
                    : "application/octet-stream";

                var headers = new Dictionary<string, HttpHeader>
                {
                    { "Content-Type", new HttpHeader("Content-Type", contentType) },
                    { "Cache-Control", new HttpHeader("Cache-Control", "no-cache, no-store, must-revalidate") },
                    { "Pragma", new HttpHeader("Pragma", "no-cache") },
                    { "Expires", new HttpHeader("Expires", "0") },
                    { "X-D365-Local-Mapped", new HttpHeader("X-D365-Local-Mapped", "true") }
                };

                e.Ok(content, headers);

                mapping.HitCount++;
                mapping.LastHitTime = DateTime.Now;
                MappingHit?.Invoke(this, new MappingHitEventArgs(mapping, url!));
            }
            catch (Exception ex)
            {
                Log(L.T(
                    $"[错误] 读取本地文件失败 ({mapping.LocalFilePath}): {ex.Message}",
                    $"[Error] Failed to read local file ({mapping.LocalFilePath}): {ex.Message}"));
            }

            return Task.CompletedTask;
        }

        private void Log(string message)
        {
            LogMessage?.Invoke(this, message);
        }

        public void Dispose()
        {
            Stop();
        }
    }
}
