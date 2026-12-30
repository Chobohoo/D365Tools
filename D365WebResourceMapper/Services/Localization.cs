using System;

namespace D365WebResourceMapper.Services
{
    public static class L
    {
        public const string ZhCn = "zh-CN";
        public const string EnUs = "en-US";

        public static string CurrentLanguage { get; set; } = ZhCn;

        public static bool IsEnglish =>
            string.Equals(CurrentLanguage, EnUs, StringComparison.OrdinalIgnoreCase);

        public static string T(string zh, string en)
        {
            return IsEnglish ? en : zh;
        }
    }
}
