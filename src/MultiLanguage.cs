// ERP Framework — Multi-Language Resource Manager
// Thread-safe, cached resource string lookup with culture fallback chain.
// Supports ja-JP (default), en-US, zh-CN; date/number formats always use ja-JP
// regardless of the display language to ensure consistent ERP data entry.

using System;
using System.Globalization;
using System.Threading;
using System.Collections.Generic;

namespace Enterprise.ERP
{
    /// <summary>
    /// Multi-language resource lookup. Sealed; use static methods only.
    /// Resource keys follow the pattern CM_AM######.
    /// </summary>
    public sealed class MultiLanguage
    {
        public const string DEFAULT_CULTURE_NAME = "ja-JP";

        private const string NotFoundMessage = "{0} not found.";
        private static readonly Dictionary<string, string> LoadedResource = new Dictionary<string, string>();
        private static readonly object LOCK = new object();

        private MultiLanguage() { }

        /// <summary>Get resource string for the current thread's UI culture.</summary>
        public static string Get(string key)
            => Get(key, Thread.CurrentThread.CurrentUICulture);

        /// <summary>Get resource string for a named culture.</summary>
        public static string Get(string key, string cultureName)
            => Get(key, new CultureInfo(cultureName, true));

        /// <summary>Get resource string for a specific <see cref="CultureInfo"/>.</summary>
        public static string Get(string key, CultureInfo culture)
            => GetServerReport(key, culture);

        /// <summary>
        /// Core lookup: checks in-process cache first, then loads from embedded .resources assembly.
        /// Handles &#160; (non-breaking space) and escape sequences (\r, \n, \t) stored in resource values.
        /// </summary>
        public static string GetServerReport(string key, CultureInfo culture)
        {
            string fullKey = culture.Name + key;
            if (!LoadedResource.ContainsKey(fullKey))
            {
                var asm = System.Reflection.MethodBase.GetCurrentMethod().DeclaringType.Assembly;
                var rm  = new System.Resources.ResourceManager("ERPResource", asm);
                var raw = rm.GetString(key, culture);
                if (raw == null)
                    throw new ApplicationException(string.Format(NotFoundMessage, key));

                // Normalize non-breaking space placeholder and escape sequences
                raw = raw.Replace("&#160;", " ");
                raw = raw.Replace(@"\r", "\r").Replace(@"\n", "\n")
                         .Replace(@"\v", "\v").Replace(@"\t", "\t");

                lock (LOCK)
                {
                    if (!LoadedResource.ContainsKey(fullKey))
                        LoadedResource.Add(fullKey, raw);
                }
            }
            return LoadedResource[fullKey];
        }

        public static string GetServerReport(string key)
            => GetServerReport(key, Thread.CurrentThread.CurrentUICulture);

        /// <summary>
        /// Set the current thread's culture for UI display.
        /// Date and number formats are pinned to ja-JP regardless of the display language
        /// to prevent locale-specific number parsing issues in ERP calculations.
        /// </summary>
        public static void SetCurrentThreadCulture(string cultureName)
        {
            Thread.CurrentThread.CurrentCulture =
                CultureInfo.CreateSpecificCulture(cultureName);
            Thread.CurrentThread.CurrentUICulture =
                Thread.CurrentThread.CurrentCulture;

            var defaultFmt = CultureInfo.CreateSpecificCulture(DEFAULT_CULTURE_NAME);
            Thread.CurrentThread.CurrentCulture.DateTimeFormat =
                defaultFmt.DateTimeFormat;
            Thread.CurrentThread.CurrentCulture.NumberFormat =
                defaultFmt.NumberFormat;
        }

        /// <summary>
        /// Map a browser Accept-Language value to one of the three supported cultures.
        /// Unknown cultures default to ja-JP.
        /// </summary>
        public static string GetValidCulture(string requestCulture)
        {
            if (string.IsNullOrEmpty(requestCulture)) return DEFAULT_CULTURE_NAME;

            string upper = requestCulture.ToUpperInvariant();
            if (upper.StartsWith("EN")) return "en-US";
            if (upper.StartsWith("ZH") || upper.StartsWith("ZH-CN")
                || upper.StartsWith("ZH-HANS")) return "zh-CN";
            return DEFAULT_CULTURE_NAME;
        }
    }
}
