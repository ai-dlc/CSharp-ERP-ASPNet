// ERP Framework — Application Log Writer
// Writes to three sinks based on company-level configuration:
//   1. Windows Event Log  (severity → EventLogEntryType)
//   2. SQL Server LOG table (parameterized INSERT, no string concat)
//   3. Text file (placeholder; implementation deferred)
// Sink selection is driven by per-company flags in the MyComp settings table.

using System;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Reflection;
using System.Text;
using System.Threading;

namespace Enterprise.ERP
{
    /// <summary>
    /// Centralized application log writer. Sealed; call via static Write() overloads.
    /// </summary>
    public sealed class AllegroLog
    {
        private const string EventSourceName = "ERP";
        private AllegroLog() { }

        /// <summary>Write a plain message at the specified exception level.</summary>
        public static void Write(CommonData commonData, ExceptionLevel level, string message)
            => Write(commonData, message, level, string.Empty, string.Empty);

        /// <summary>Write a caught exception with full stack trace and system context.</summary>
        public static void Write(CommonData commonData, Exception ex, ExceptionLevel level)
        {
            var sb = new StringBuilder(2048);
            sb.Append(MultiLanguage.Get("CM_AM000445")).Append(ex.Source);
            sb.Append("\r\n").Append(MultiLanguage.Get("CM_AM000447")).Append(ex.GetType().FullName);
            sb.Append("\r\n").Append(MultiLanguage.Get("CM_AM000492")).Append(ex.Message);
            sb.Append("\r\n").Append(MultiLanguage.Get("CM_AM000501")).Append(ex.StackTrace);

            var ctx = new StringBuilder(1024);
            ctx.Append(MultiLanguage.Get("CM_AM000438")).Append(DateTime.Now);
            ctx.Append("\r\n").Append(MultiLanguage.Get("CM_AM000490")).Append(Environment.MachineName);
            ctx.Append("\r\n").Append(MultiLanguage.Get("CM_AM000431")).Append(AppDomain.CurrentDomain.FriendlyName);
            ctx.Append("\r\n").Append(MultiLanguage.Get("CM_AM000432")).Append(Assembly.GetCallingAssembly().FullName);
            ctx.Append("\r\n").Append(MultiLanguage.Get("CM_AM000504")).Append(Thread.CurrentThread.ManagedThreadId);

            Write(commonData, ex.Message, level, sb.ToString(), ctx.ToString());
        }

        private static void Write(
            CommonData commonData,
            string message,
            ExceptionLevel level,
            string exceptionDesc,
            string referenceInfo)
        {
            bool withinTraceLevel =
                commonData.TraceLevel == TraceLevel.Verbose ||
                (int)level >= (int)commonData.TraceLevel;

            if (!withinTraceLevel) return;

            // ── Sink 1: Windows Event Log ────────────────────────────────────
            bool writeEvent = false;
            try { writeEvent = MyComp.GetIsLogWriteToEventLog(commonData.CompCode); }
            catch { /* default false */ }

            if (writeEvent)
            {
                try
                {
                    var entryType = level switch
                    {
                        ExceptionLevel.Warning   => EventLogEntryType.Warning,
                        ExceptionLevel.Error     => EventLogEntryType.Error,
                        ExceptionLevel.FatalError => EventLogEntryType.Error,
                        _                        => EventLogEntryType.Information,
                    };
                    string entry = $"CompCode: {commonData.CompCode}\nProgram: {commonData.PageID}\nUser: {commonData.UserName}\n{message}";
                    if (entry.Length > 1023) entry = entry[..1022];
                    EventLog.WriteEntry(EventSourceName, entry, entryType);
                }
                catch { /* never let log failure cascade */ }
            }

            // ── Sink 2: SQL Server LOG table ─────────────────────────────────
            bool writeDb = true;
            try { writeDb = MyComp.GetIsLogWriteToDatabase(commonData.CompCode); }
            catch { /* default true */ }

            if (writeDb)
            {
                string sql =
                    $"INSERT INTO {DBAccess.GetDBSchema(commonData.CompCode, UnitID.CM, "[LOG]")}" +
                    "([MESSAGE],[EXCEPTION_LEVEL],[EXCEPTION_DESC],[REF_INFO],[INSERT_USER_NAME],[INSERT_PRG_NAME])" +
                    " VALUES (@Msg,@Lvl,@Desc,@Ref,@User,@Prg)";

                using var cn = new SqlConnection(DBAccess.GetConnectionString(commonData));
                using var cm = new SqlCommand(sql, cn);
                cm.Parameters.Add("@Msg",  SqlDbType.NVarChar, 500).Value  = ConvertDBData.ToNVarChar(message);
                cm.Parameters.Add("@Lvl",  SqlDbType.NVarChar, 10).Value   = ConvertDBData.ToNVarChar(level.ToString());
                cm.Parameters.Add("@Desc", SqlDbType.NVarChar, 2000).Value = ConvertDBData.ToNVarChar(exceptionDesc);
                cm.Parameters.Add("@Ref",  SqlDbType.NVarChar, 1000).Value = ConvertDBData.ToNVarChar(referenceInfo);
                cm.Parameters.Add("@User", SqlDbType.NVarChar, 50).Value   = ConvertDBData.ToNVarChar(commonData.UserName);
                cm.Parameters.Add("@Prg",  SqlDbType.NVarChar, 50).Value   = ConvertDBData.ToNVarChar(commonData.PageID);

                cn.Open();
                cm.ExecuteNonQuery();
            }
        }
    }
}
