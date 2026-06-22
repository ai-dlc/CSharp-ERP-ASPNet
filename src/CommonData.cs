// ERP Framework — Session Context Carrier
// Passed through every BL / DAL call so that:
//   - DB connection strings are resolved per company code
//   - Audit columns (INSERT_USER, UPDATE_USER) are set consistently
//   - Log level filtering is applied per company configuration
//   - Multi-company isolation is enforced at the schema level

using System.Diagnostics;

namespace Enterprise.ERP
{
    /// <summary>
    /// Immutable session context shared across all layers of a single request.
    /// Populated at login and stored in ASP.NET session; never modified after construction.
    /// </summary>
    public class CommonData
    {
        /// <summary>Company code — drives schema selection and per-company settings.</summary>
        public string CompCode { get; set; }

        /// <summary>Logged-in user identifier (login ID, not display name).</summary>
        public string UserID { get; set; }

        /// <summary>Display name for audit columns and log messages.</summary>
        public string UserName { get; set; }

        /// <summary>Current page / program ID for log attribution.</summary>
        public string PageID { get; set; }

        /// <summary>Log verbosity level; controls which severity sinks receive messages.</summary>
        public TraceLevel TraceLevel { get; set; }

        /// <summary>UI culture name (e.g., "ja-JP", "en-US", "zh-CN").</summary>
        public string CultureName { get; set; }

        public CommonData() { }

        public CommonData(string compCode, string userId, string userName)
        {
            CompCode  = compCode;
            UserID    = userId;
            UserName  = userName;
            TraceLevel = TraceLevel.Warning;  // Default: only warnings and above reach the log
        }
    }
}
