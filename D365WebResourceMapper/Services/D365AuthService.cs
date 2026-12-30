using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using D365WebResourceMapper.Models;
using Microsoft.Identity.Client;

namespace D365WebResourceMapper.Services
{
    public class AuthSessionInfo
    {
        public string Username { get; set; } = string.Empty;
        public string EnvironmentUrl { get; set; } = string.Empty;
        public string AccessToken { get; set; } = string.Empty;
        public DateTimeOffset ExpiresOn { get; set; }
    }

    public class D365AuthService
    {
        private static readonly object CacheFileLock = new object();
        private readonly string _tokenCacheFilePath;

        private IPublicClientApplication? _pca;
        private string _currentClientId = string.Empty;
        private string _currentTenantId = string.Empty;
        private string _currentRedirectUri = string.Empty;

        public AuthSessionInfo? CurrentSession { get; private set; }

        public bool IsSignedIn => CurrentSession != null && !string.IsNullOrWhiteSpace(CurrentSession.Username);

        public D365AuthService(string tokenCacheFilePath)
        {
            _tokenCacheFilePath = tokenCacheFilePath;
        }

        private IPublicClientApplication GetOrCreateApp(AppConfig config)
        {
            var clientId = string.IsNullOrWhiteSpace(config.ClientId)
                ? "51f81489-12ee-4a9e-aaae-a2591f45987d"
                : config.ClientId.Trim();
            var tenantId = string.IsNullOrWhiteSpace(config.TenantId)
                ? "organizations"
                : config.TenantId.Trim();
            var redirectUri = string.IsNullOrWhiteSpace(config.RedirectUri)
                ? "http://localhost"
                : config.RedirectUri.Trim();

            if (_pca != null &&
                string.Equals(_currentClientId, clientId, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(_currentTenantId, tenantId, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(_currentRedirectUri, redirectUri, StringComparison.OrdinalIgnoreCase))
            {
                return _pca;
            }

            _pca = PublicClientApplicationBuilder
                .Create(clientId)
                .WithAuthority($"https://login.microsoftonline.com/{tenantId}")
                .WithRedirectUri(redirectUri)
                .Build();

            ConfigurePersistentCache(_pca.UserTokenCache);

            _currentClientId = clientId;
            _currentTenantId = tenantId;
            _currentRedirectUri = redirectUri;

            return _pca;
        }

        private void ConfigurePersistentCache(ITokenCache tokenCache)
        {
            tokenCache.SetBeforeAccess(args =>
            {
                lock (CacheFileLock)
                {
                    if (!File.Exists(_tokenCacheFilePath))
                    {
                        return;
                    }

                    try
                    {
                        var encrypted = File.ReadAllBytes(_tokenCacheFilePath);
                        var decrypted = ProtectedData.Unprotect(encrypted, null, DataProtectionScope.CurrentUser);
                        args.TokenCache.DeserializeMsalV3(decrypted);
                    }
                    catch
                    {
                        // Ignore unreadable/corrupted cache file
                    }
                }
            });

            tokenCache.SetAfterAccess(args =>
            {
                if (!args.HasStateChanged)
                {
                    return;
                }

                lock (CacheFileLock)
                {
                    var dir = Path.GetDirectoryName(_tokenCacheFilePath);
                    if (!string.IsNullOrEmpty(dir))
                    {
                        Directory.CreateDirectory(dir);
                    }

                    var data = args.TokenCache.SerializeMsalV3();
                    var encrypted = ProtectedData.Protect(data, null, DataProtectionScope.CurrentUser);
                    File.WriteAllBytes(_tokenCacheFilePath, encrypted);
                }
            });
        }

        public static string NormalizeEnvironmentUrl(string url)
        {
            var trimmed = (url ?? string.Empty).Trim().TrimEnd('/');
            if (!trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase) &&
                !trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
            {
                trimmed = "https://" + trimmed;
            }

            var uri = new Uri(trimmed);
            return $"{uri.Scheme}://{uri.Authority}";
        }

        private static string[] GetScopes(string normalizedEnvUrl)
        {
            return new[] { $"{normalizedEnvUrl}/user_impersonation" };
        }

        /// <summary>
        /// Attempts to silently restore a previously authorized session from the encrypted local token cache.
        /// </summary>
        public async Task<AuthSessionInfo?> TrySilentLoginAsync(AppConfig config, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(config.D365Url))
            {
                return null;
            }

            var envUrl = NormalizeEnvironmentUrl(config.D365Url);
            var app = GetOrCreateApp(config);
            var accounts = (await app.GetAccountsAsync().ConfigureAwait(false)).ToList();
            if (accounts.Count == 0)
            {
                CurrentSession = null;
                return null;
            }

            var targetAccount = accounts.FirstOrDefault(a =>
                    string.Equals(a.Username, config.LastAccountUsername, StringComparison.OrdinalIgnoreCase))
                ?? accounts.First();

            try
            {
                var result = await app
                    .AcquireTokenSilent(GetScopes(envUrl), targetAccount)
                    .ExecuteAsync(ct)
                    .ConfigureAwait(false);

                CurrentSession = new AuthSessionInfo
                {
                    Username = result.Account.Username,
                    EnvironmentUrl = envUrl,
                    AccessToken = result.AccessToken,
                    ExpiresOn = result.ExpiresOn
                };
                return CurrentSession;
            }
            catch (MsalUiRequiredException)
            {
                CurrentSession = null;
                return null;
            }
        }

        /// <summary>
        /// Opens interactive sign-in in the user's browser and caches the token for future runs.
        /// </summary>
        public async Task<AuthSessionInfo> LoginInteractiveAsync(AppConfig config, bool forceSelectAccount = false, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(config.D365Url))
            {
                throw new InvalidOperationException(L.T("请先填写 D365 环境地址。", "Please configure the D365 environment URL first."));
            }

            var envUrl = NormalizeEnvironmentUrl(config.D365Url);
            var app = GetOrCreateApp(config);

            var builder = app
                .AcquireTokenInteractive(GetScopes(envUrl))
                .WithUseEmbeddedWebView(false);

            if (forceSelectAccount)
            {
                builder = builder.WithPrompt(Prompt.SelectAccount);
            }

            var result = await builder.ExecuteAsync(ct).ConfigureAwait(false);

            CurrentSession = new AuthSessionInfo
            {
                Username = result.Account.Username,
                EnvironmentUrl = envUrl,
                AccessToken = result.AccessToken,
                ExpiresOn = result.ExpiresOn
            };

            return CurrentSession;
        }

        /// <summary>
        /// Gets a valid access token silently, falling back to interactive sign-in only if required.
        /// </summary>
        public async Task<AuthSessionInfo> GetValidSessionAsync(AppConfig config, CancellationToken ct = default)
        {
            var silent = await TrySilentLoginAsync(config, ct).ConfigureAwait(false);
            if (silent != null)
            {
                return silent;
            }

            return await LoginInteractiveAsync(config, forceSelectAccount: false, ct).ConfigureAwait(false);
        }

        public async Task SignOutAsync(AppConfig config)
        {
            if (_pca != null)
            {
                var accounts = await _pca.GetAccountsAsync().ConfigureAwait(false);
                foreach (var account in accounts)
                {
                    await _pca.RemoveAsync(account).ConfigureAwait(false);
                }
            }

            lock (CacheFileLock)
            {
                if (File.Exists(_tokenCacheFilePath))
                {
                    try
                    {
                        File.Delete(_tokenCacheFilePath);
                    }
                    catch
                    {
                        // Ignore delete failure
                    }
                }
            }

            CurrentSession = null;
        }
    }
}
