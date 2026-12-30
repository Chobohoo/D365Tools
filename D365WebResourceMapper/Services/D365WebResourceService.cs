using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using D365WebResourceMapper.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace D365WebResourceMapper.Services
{
    public class WhoAmIInfo
    {
        public Guid UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string DomainName { get; set; } = string.Empty;
    }

    public class PublishSummary
    {
        public List<string> Succeeded { get; } = new List<string>();
        public List<(string Name, string Reason)> Failed { get; } = new List<(string, string)>();
        public bool Published { get; set; }
    }

    public class D365WebResourceService
    {
        private readonly D365AuthService _authService;

        public D365WebResourceService(D365AuthService authService)
        {
            _authService = authService;
        }

        private static HttpClient CreateHttpClient(AuthSessionInfo session)
        {
            var handler = new HttpClientHandler
            {
                // Bypass the local interception proxy when calling Dataverse Web API directly
                UseProxy = false
            };

            var client = new HttpClient(handler)
            {
                BaseAddress = new Uri($"{session.EnvironmentUrl}/api/data/v9.2/"),
                Timeout = TimeSpan.FromMinutes(3)
            };

            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
            client.DefaultRequestHeaders.Add("OData-MaxVersion", "4.0");
            client.DefaultRequestHeaders.Add("OData-Version", "4.0");
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            return client;
        }

        public async Task<WhoAmIInfo> VerifyConnectionAsync(AppConfig config, CancellationToken ct = default)
        {
            var session = await _authService.GetValidSessionAsync(config, ct).ConfigureAwait(false);
            using var client = CreateHttpClient(session);

            var resp = await client.GetAsync("WhoAmI", ct).ConfigureAwait(false);
            var body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode)
            {
                throw new InvalidOperationException($"WhoAmI 调用失败 ({(int)resp.StatusCode}): {ExtractErrorMessage(body)}");
            }

            var json = JObject.Parse(body);
            var userId = Guid.Parse(json["UserId"]?.ToString() ?? Guid.Empty.ToString());
            var info = new WhoAmIInfo
            {
                UserId = userId,
                DomainName = session.Username
            };

            try
            {
                var userResp = await client.GetAsync($"systemusers({userId})?$select=fullname,domainname", ct).ConfigureAwait(false);
                if (userResp.IsSuccessStatusCode)
                {
                    var userJson = JObject.Parse(await userResp.Content.ReadAsStringAsync().ConfigureAwait(false));
                    info.FullName = userJson["fullname"]?.ToString() ?? string.Empty;
                    var domainName = userJson["domainname"]?.ToString();
                    if (!string.IsNullOrWhiteSpace(domainName))
                    {
                        info.DomainName = domainName!;
                    }
                }
            }
            catch
            {
                // Non-fatal: WhoAmI already succeeded
            }

            return info;
        }

        /// <summary>
        /// Checks whether each mapped WebResource exists in D365 and suggests similar names if not found.
        /// </summary>
        public async Task CheckMappingsAsync(
            AppConfig config,
            IReadOnlyList<MappingItem> items,
            Action? onItemUpdated = null,
            IProgress<string>? progress = null,
            CancellationToken ct = default)
        {
            if (items.Count == 0)
            {
                return;
            }

            foreach (var item in items)
            {
                item.RemoteStatus = RemoteMatchState.Checking;
                item.RemoteStatusDetail = string.Empty;
            }
            onItemUpdated?.Invoke();

            var session = await _authService.GetValidSessionAsync(config, ct).ConfigureAwait(false);
            using var client = CreateHttpClient(session);

            var matchedCount = 0;
            var notFoundCount = 0;

            foreach (var item in items)
            {
                ct.ThrowIfCancellationRequested();

                var wrName = item.NormalizedWebResourceName();
                if (string.IsNullOrWhiteSpace(wrName))
                {
                    item.RemoteStatus = RemoteMatchState.NotFound;
                    item.RemoteStatusDetail = "名称为空";
                    notFoundCount++;
                    onItemUpdated?.Invoke();
                    continue;
                }

                try
                {
                    var id = await FindWebResourceIdAsync(client, wrName, ct).ConfigureAwait(false);
                    if (id.HasValue)
                    {
                        item.RemoteStatus = RemoteMatchState.Matched;
                        item.RemoteStatusDetail = id.Value.ToString();
                        matchedCount++;
                        progress?.Report(L.T($"[D365 已找到] {wrName}", $"[D365 Found] {wrName}"));
                    }
                    else
                    {
                        item.RemoteStatus = RemoteMatchState.NotFound;
                        notFoundCount++;

                        var fileName = Path.GetFileName(wrName);
                        var suggestions = await FindSimilarWebResourcesAsync(client, fileName, ct).ConfigureAwait(false);
                        if (suggestions.Count > 0)
                        {
                            item.RemoteStatusDetail = L.T($"相似: {suggestions[0]}", $"Similar: {suggestions[0]}");
                            progress?.Report(L.T(
                                $"[D365 未找到] {wrName} -> 发现相似名称: {string.Join(", ", suggestions)}",
                                $"[D365 Not Found] {wrName} -> Similar: {string.Join(", ", suggestions)}"));
                        }
                        else
                        {
                            item.RemoteStatusDetail = string.Empty;
                            progress?.Report(L.T($"[D365 未找到] {wrName}", $"[D365 Not Found] {wrName}"));
                        }
                    }
                }
                catch (Exception ex)
                {
                    item.RemoteStatus = RemoteMatchState.Error;
                    item.RemoteStatusDetail = ex.Message;
                    progress?.Report(L.T($"[检测失败] {wrName}: {ex.Message}", $"[Check Failed] {wrName}: {ex.Message}"));
                }

                onItemUpdated?.Invoke();
            }

            progress?.Report(L.T(
                $"D365 远端匹配检测完成：已匹配 {matchedCount} 个，未找到 {notFoundCount} 个。",
                $"D365 remote check finished: {matchedCount} matched, {notFoundCount} not found."));
        }

        public async Task<PublishSummary> SaveAndPublishAsync(
            AppConfig config,
            IReadOnlyList<MappingItem> selectedItems,
            IProgress<string>? progress = null,
            CancellationToken ct = default)
        {
            var summary = new PublishSummary();
            if (selectedItems.Count == 0)
            {
                return summary;
            }

            progress?.Report(L.T("正在获取 D365 授权令牌...", "Acquiring D365 access token..."));
            var session = await _authService.GetValidSessionAsync(config, ct).ConfigureAwait(false);

            using var client = CreateHttpClient(session);
            var updatedIds = new List<Guid>();

            foreach (var item in selectedItems)
            {
                ct.ThrowIfCancellationRequested();

                var wrName = item.NormalizedWebResourceName();
                if (string.IsNullOrWhiteSpace(wrName))
                {
                    summary.Failed.Add((L.T("(空名称)", "(Empty Name)"), L.T("WebResource 名称为空", "WebResource name is empty")));
                    continue;
                }

                if (string.IsNullOrWhiteSpace(item.LocalFilePath) || !File.Exists(item.LocalFilePath))
                {
                    summary.Failed.Add((wrName, L.T($"本地文件不存在: {item.LocalFilePath}", $"Local file not found: {item.LocalFilePath}")));
                    progress?.Report(L.T($"[跳过] {wrName} - 本地文件不存在", $"[Skipped] {wrName} - Local file not found"));
                    continue;
                }

                try
                {
                    progress?.Report(L.T($"正在查询 WebResource: {wrName} ...", $"Querying WebResource: {wrName} ..."));
                    var webResourceId = await FindWebResourceIdAsync(client, wrName, ct).ConfigureAwait(false);
                    if (!webResourceId.HasValue)
                    {
                        item.RemoteStatus = RemoteMatchState.NotFound;
                        item.RemoteStatusDetail = string.Empty;
                        summary.Failed.Add((wrName, L.T("D365 中未找到同名的 WebResource", "WebResource not found in D365")));
                        progress?.Report(L.T($"[失败] 未在 D365 中找到: {wrName}", $"[Failed] Not found in D365: {wrName}"));
                        continue;
                    }

                    item.RemoteStatus = RemoteMatchState.Matched;
                    item.RemoteStatusDetail = webResourceId.Value.ToString();

                    progress?.Report(L.T($"正在上传内容: {wrName} ...", $"Uploading content: {wrName} ..."));
                    var bytes = File.ReadAllBytes(item.LocalFilePath);
                    var base64 = Convert.ToBase64String(bytes);

                    await UpdateWebResourceContentAsync(client, webResourceId.Value, base64, ct).ConfigureAwait(false);

                    updatedIds.Add(webResourceId.Value);
                    summary.Succeeded.Add(wrName);
                    progress?.Report(L.T($"[已保存] {wrName} ({bytes.Length:N0} bytes)", $"[Saved] {wrName} ({bytes.Length:N0} bytes)"));
                }
                catch (Exception ex)
                {
                    summary.Failed.Add((wrName, ex.Message));
                    progress?.Report(L.T($"[失败] {wrName}: {ex.Message}", $"[Failed] {wrName}: {ex.Message}"));
                }
            }

            if (updatedIds.Count > 0)
            {
                progress?.Report(L.T(
                    $"正在批量发布 {updatedIds.Count} 个 WebResource (PublishXml)...",
                    $"Publishing {updatedIds.Count} WebResource(s) (PublishXml)..."));
                await PublishWebResourcesAsync(client, updatedIds, ct).ConfigureAwait(false);
                summary.Published = true;
                progress?.Report(L.T(
                    $"[发布完成] 成功保存并发布 {updatedIds.Count} 个 WebResource。",
                    $"[Published] Successfully saved and published {updatedIds.Count} WebResource(s)."));
            }
            else
            {
                progress?.Report(L.T(
                    "没有成功保存的 WebResource，已跳过发布步骤。",
                    "No WebResources were saved; skipped publishing."));
            }

            return summary;
        }

        private static async Task<Guid?> FindWebResourceIdAsync(HttpClient client, string webResourceName, CancellationToken ct)
        {
            var escaped = webResourceName.Replace("'", "''");
            var query = $"webresourceset?$select=webresourceid,name&$filter=name eq '{Uri.EscapeDataString(escaped)}'";

            var resp = await client.GetAsync(query, ct).ConfigureAwait(false);
            var body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode)
            {
                throw new InvalidOperationException($"查询失败 ({(int)resp.StatusCode}): {ExtractErrorMessage(body)}");
            }

            var json = JObject.Parse(body);
            var value = json["value"] as JArray;
            var first = value?.FirstOrDefault();
            if (first == null)
            {
                return null;
            }

            return Guid.Parse(first["webresourceid"]!.ToString());
        }

        private static async Task<List<string>> FindSimilarWebResourcesAsync(HttpClient client, string fileName, CancellationToken ct)
        {
            var results = new List<string>();
            if (string.IsNullOrWhiteSpace(fileName))
            {
                return results;
            }

            try
            {
                var escaped = fileName.Replace("'", "''");
                var query = $"webresourceset?$select=name&$filter=endswith(name,'{Uri.EscapeDataString(escaped)}')&$top=3";
                var resp = await client.GetAsync(query, ct).ConfigureAwait(false);
                if (!resp.IsSuccessStatusCode)
                {
                    return results;
                }

                var body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                var json = JObject.Parse(body);
                if (json["value"] is JArray arr)
                {
                    foreach (var token in arr)
                    {
                        var name = token["name"]?.ToString();
                        if (!string.IsNullOrWhiteSpace(name))
                        {
                            results.Add(name!);
                        }
                    }
                }
            }
            catch
            {
                // Suggestion lookup is best-effort
            }

            return results;
        }

        private static async Task UpdateWebResourceContentAsync(HttpClient client, Guid webResourceId, string base64Content, CancellationToken ct)
        {
            var payload = JsonConvert.SerializeObject(new { content = base64Content });
            using var request = new HttpRequestMessage(new HttpMethod("PATCH"), $"webresourceset({webResourceId})")
            {
                Content = new StringContent(payload, Encoding.UTF8, "application/json")
            };

            var resp = await client.SendAsync(request, ct).ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode)
            {
                var body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                throw new InvalidOperationException($"保存失败 ({(int)resp.StatusCode}): {ExtractErrorMessage(body)}");
            }
        }

        private static async Task PublishWebResourcesAsync(HttpClient client, IReadOnlyList<Guid> webResourceIds, CancellationToken ct)
        {
            var sb = new StringBuilder();
            sb.Append("<importexportxml><webresources>");
            foreach (var id in webResourceIds)
            {
                sb.Append("<webresource>{").Append(id.ToString("D")).Append("}</webresource>");
            }
            sb.Append("</webresources></importexportxml>");

            var payload = JsonConvert.SerializeObject(new { ParameterXml = sb.ToString() });
            using var content = new StringContent(payload, Encoding.UTF8, "application/json");
            var resp = await client.PostAsync("PublishXml", content, ct).ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode)
            {
                var body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                throw new InvalidOperationException($"发布失败 ({(int)resp.StatusCode}): {ExtractErrorMessage(body)}");
            }
        }

        private static string ExtractErrorMessage(string responseBody)
        {
            if (string.IsNullOrWhiteSpace(responseBody))
            {
                return "无详细信息";
            }

            try
            {
                var json = JObject.Parse(responseBody);
                var msg = json["error"]?["message"]?.ToString();
                if (!string.IsNullOrWhiteSpace(msg))
                {
                    return msg!;
                }
            }
            catch
            {
                // Not JSON
            }

            return responseBody.Length > 300 ? responseBody.Substring(0, 300) + "..." : responseBody;
        }
    }
}
