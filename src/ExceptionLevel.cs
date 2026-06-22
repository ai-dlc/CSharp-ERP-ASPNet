// ERP Framework — Exception Severity Enumeration
// Maps to Windows Event Log entry types and controls which messages
// reach which log sinks based on the company-level TraceLevel setting.

namespace Enterprise.ERP
{
    /// <summary>
    /// Exception severity levels, ordered from lowest to highest.
    /// Used by AllegroLog to filter output based on the configured TraceLevel.
    /// </summary>
    public enum ExceptionLevel
    {
        /// <summary>Verbose debug output (developer use only).</summary>
        Verbose = 0,

        /// <summary>Informational messages (business process milestones).</summary>
        Info = 1,

        /// <summary>Non-critical warnings (data validation, recoverable states).</summary>
        Warning = 2,

        /// <summary>Application errors requiring attention but not stopping the process.</summary>
        Error = 3,

        /// <summary>Fatal errors requiring immediate intervention; process cannot continue.</summary>
        FatalError = 4,

        /// <summary>Catch-all; treated as lowest priority in log filtering.</summary>
        Undefined = 99,
    }
}
