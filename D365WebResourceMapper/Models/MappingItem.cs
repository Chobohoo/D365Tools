using System;
using System.IO;
using D365WebResourceMapper.Services;
using Newtonsoft.Json;

namespace D365WebResourceMapper.Models
{
    public enum RemoteMatchState
    {
        Unknown,
        Checking,
        Matched,
        NotFound,
        Error
    }

    public class MappingItem
    {
        public bool Enabled { get; set; } = true;

        /// <summary>
        /// D365 WebResource unique name, e.g. "new_/js/account.js"
        /// </summary>
        public string WebResourceName { get; set; } = string.Empty;

        /// <summary>
        /// Full path to local file on disk
        /// </summary>
        public string LocalFilePath { get; set; } = string.Empty;

        [JsonIgnore]
        public int HitCount { get; set; }

        [JsonIgnore]
        public DateTime? LastHitTime { get; set; }

        [JsonIgnore]
        public RemoteMatchState RemoteStatus { get; set; } = RemoteMatchState.Unknown;

        [JsonIgnore]
        public string RemoteStatusDetail { get; set; } = string.Empty;

        [JsonIgnore]
        public bool IsLocalFileOk => !string.IsNullOrWhiteSpace(LocalFilePath) && File.Exists(LocalFilePath);

        [JsonIgnore]
        public string FileStatus =>
            string.IsNullOrWhiteSpace(LocalFilePath)
                ? L.T("未选择文件", "Not Selected")
                : (File.Exists(LocalFilePath) ? L.T("正常", "OK") : L.T("文件不存在", "Missing"));

        [JsonIgnore]
        public string RemoteStatusDisplay => RemoteStatus switch
        {
            RemoteMatchState.Checking => L.T("检测中...", "Checking..."),
            RemoteMatchState.Matched => L.T("✓ 已匹配", "✓ Matched"),
            RemoteMatchState.NotFound => string.IsNullOrWhiteSpace(RemoteStatusDetail)
                ? L.T("✗ 未找到", "✗ Not Found")
                : $"{L.T("✗ 未找到", "✗ Not Found")} ({RemoteStatusDetail})",
            RemoteMatchState.Error => string.IsNullOrWhiteSpace(RemoteStatusDetail)
                ? L.T("! 检测失败", "! Error")
                : $"{L.T("! 失败", "! Error")}: {RemoteStatusDetail}",
            _ => L.T("未检测", "Unchecked")
        };

        [JsonIgnore]
        public string LastHitDisplay =>
            LastHitTime.HasValue
                ? L.T($"{HitCount} 次 ({LastHitTime.Value:HH:mm:ss})", $"{HitCount} ({LastHitTime.Value:HH:mm:ss})")
                : L.T("0 次", "0");

        public string NormalizedWebResourceName()
        {
            return (WebResourceName ?? string.Empty).Trim().TrimStart('/');
        }
    }
}
