// ERP Framework — Custom Exception Type
// Carries CommonData context so AllegroLog can write company-scoped,
// user-attributed log entries without needing the session object at the
// catch site.

using System;

namespace Enterprise.ERP
{
    /// <summary>
    /// ERP application exception that bundles session context for structured logging.
    /// Throw this instead of plain Exception when the error should be written to the LOG table.
    /// </summary>
    public class AllegroException : ApplicationException
    {
        /// <summary>Session context (company, user, page) for log attribution.</summary>
        public CommonData CommonData { get; }

        /// <summary>Severity to use when writing to AllegroLog.</summary>
        public ExceptionLevel ExceptionLevel { get; }

        public AllegroException(CommonData commonData, ExceptionLevel level, string message)
            : base(message)
        {
            CommonData    = commonData;
            ExceptionLevel = level;
        }

        public AllegroException(CommonData commonData, ExceptionLevel level, string message, Exception innerException)
            : base(message, innerException)
        {
            CommonData    = commonData;
            ExceptionLevel = level;
        }

        /// <summary>
        /// Convenience factory: wrap a caught exception as an ERP fatal error
        /// and log it automatically. Returns the wrapped exception for re-throw.
        /// </summary>
        public static AllegroException WrapAndLog(CommonData commonData, Exception inner, ExceptionLevel level = ExceptionLevel.Error)
        {
            var ex = new AllegroException(commonData, level, inner.Message, inner);
            AllegroLog.Write(ex);
            return ex;
        }
    }
}
