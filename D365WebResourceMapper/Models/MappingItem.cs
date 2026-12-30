using System;
using System.IO;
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
        public string FileStatus =>
            string.IsNullOrWhiteSpace(LocalFilePath)
                ? "未选择文件"
                : (File.Exists(LocalFilePath) ? "正常" : "文件不存在");

        [JsonIgnore]
        public string RemoteStatusDisplay => RemoteStatus switch
        {
            RemoteMatchState.Checking => "检测中...",
            RemoteMatchState.Matched => "✓ 已匹配",
            RemoteMatchState.NotFound => string.IsNullOrWhiteSpace(RemoteStatusDetail)
                ? "✗ 未找到"
                : $"✗ 未找到 ({RemoteStatusDetail})",
            RemoteMatchState.Error => string.IsNullOrWhiteSpace(RemoteStatusDetail)
                ? "! 检测失败"
                : $"! 失败: {RemoteStatusDetail}",
            _ => "未检测"
        };

        [JsonIgnore]
        public string LastHitDisplay =>
            LastHitTime.HasValue ? $"{HitCount} 次 ({LastHitTime.Value:HH:mm:ss})" : "0 次";

        public string NormalizedWebResourceName()
        {
            return (WebResourceName ?? string.Empty).Trim().TrimStart('/');
        }
    }
}
