using System.Collections.Generic;

namespace D365WebResourceMapper.Models
{
    public class AppConfig
    {
        /// <summary>
        /// UI language: "zh-CN" (default) or "en-US".
        /// </summary>
        public string Language { get; set; } = "zh-CN";

        /// <summary>
        /// Dynamics 365 / Dataverse environment URL, e.g. https://org.crm.dynamics.com
        /// </summary>
        public string D365Url { get; set; } = string.Empty;

        /// <summary>
        /// Entra ID Application (Client) ID. Defaults to Microsoft's public Dataverse tooling Client ID.
        /// </summary>
        public string ClientId { get; set; } = "51f81489-12ee-4a9e-aaae-a2591f45987d";

        /// <summary>
        /// Tenant ID or "organizations" for multi-tenant work/school accounts.
        /// </summary>
        public string TenantId { get; set; } = "organizations";

        /// <summary>
        /// Redirect URI for interactive browser sign-in.
        /// </summary>
        public string RedirectUri { get; set; } = "http://localhost";

        /// <summary>
        /// Local proxy port.
        /// </summary>
        public int ProxyPort { get; set; } = 8899;

        /// <summary>
        /// Semicolon-separated host patterns to decrypt & inspect, e.g. "*.dynamics.com;*.crm.dynamics.cn"
        /// </summary>
        public string TargetHostPatterns { get; set; } = "*.dynamics.com;*.dynamics.cn";

        /// <summary>
        /// Last signed-in username (hint for display and silent token lookup).
        /// </summary>
        public string LastAccountUsername { get; set; } = string.Empty;

        /// <summary>
        /// Saved D365 environment URLs for quick selection per group.
        /// </summary>
        public List<string> SavedEnvironments { get; set; } = new List<string>();

        /// <summary>
        /// Recently used local folders in Batch Import dialog (up to 10, most recent first).
        /// </summary>
        public List<string> RecentBatchFolders { get; set; } = new List<string>();

        /// <summary>
        /// Last used WebResource prefix in Batch Import dialog.
        /// </summary>
        public string LastBatchPrefix { get; set; } = "new_/";

        /// <summary>
        /// Currently selected mapping group ID.
        /// </summary>
        public string ActiveGroupId { get; set; } = string.Empty;

        /// <summary>
        /// Grouped mapping configurations, each bound to its own D365 environment.
        /// </summary>
        public List<MappingGroup> Groups { get; set; } = new List<MappingGroup>();

        /// <summary>
        /// Legacy flat mappings list (auto-migrated into Groups on load).
        /// </summary>
        public List<MappingItem> Mappings { get; set; } = new List<MappingItem>();
    }
}
