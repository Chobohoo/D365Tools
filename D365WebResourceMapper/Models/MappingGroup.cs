using System;
using System.Collections.Generic;
using D365WebResourceMapper.Services;
using Newtonsoft.Json;

namespace D365WebResourceMapper.Models
{
    public class MappingGroup
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");

        public string Name { get; set; } = "默认分组";

        /// <summary>
        /// D365 / Dataverse environment URL bound to this mapping group, e.g. https://org.crm5.dynamics.com
        /// </summary>
        public string EnvironmentUrl { get; set; } = string.Empty;

        public List<MappingItem> Mappings { get; set; } = new List<MappingItem>();

        [JsonIgnore]
        public string DisplayName =>
            string.Equals(Name, "默认分组", StringComparison.Ordinal) ||
            string.Equals(Name, "Default Group", StringComparison.OrdinalIgnoreCase)
                ? L.T("默认分组", "Default Group")
                : Name;

        public override string ToString()
        {
            return DisplayName;
        }
    }
}
