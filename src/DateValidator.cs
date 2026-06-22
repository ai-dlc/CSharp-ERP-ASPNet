// ERP Framework — Input Date Validator
// Validates user-entered date strings on ERP input pages.
// Returns structured error information for UI display via MultiLanguage resource keys.

using System;

namespace Enterprise.ERP
{
    /// <summary>
    /// Validates date inputs from ERP web forms before business logic processing.
    /// </summary>
    public static class DateValidator
    {
        /// <summary>
        /// Check that the string is a parseable date within the system's valid range.
        /// </summary>
        /// <returns>True if valid; false if empty, unparseable, or out of range.</returns>
        public static bool IsValid(string dateString)
        {
            if (string.IsNullOrWhiteSpace(dateString)) return false;
            try
            {
                DateRange.ToDateTime(dateString);
                return true;
            }
            catch (FormatException)
            {
                return false;
            }
        }

        /// <summary>
        /// Validate a date range pair: from must be &lt;= to, and both must be valid.
        /// </summary>
        /// <param name="fromDateString">Start date (inclusive).</param>
        /// <param name="toDateString">End date (inclusive).</param>
        /// <param name="errorMessageKey">
        /// Out: resource key for the error message to display, or empty on success.
        /// </param>
        public static bool IsValidRange(string fromDateString, string toDateString, out string errorMessageKey)
        {
            errorMessageKey = string.Empty;

            if (!IsValid(fromDateString))
            {
                errorMessageKey = "CM_AM_DATE_FROM_INVALID";
                return false;
            }

            if (!IsValid(toDateString))
            {
                errorMessageKey = "CM_AM_DATE_TO_INVALID";
                return false;
            }

            DateTime from = DateRange.ToDateTime(fromDateString);
            DateTime to   = DateRange.ToDateTime(toDateString);

            if (from > to)
            {
                errorMessageKey = "CM_AM_DATE_RANGE_ORDER";
                return false;
            }

            return true;
        }

        /// <summary>
        /// Parse to DateTime or return <see cref="DateRange.MinValue"/> silently.
        /// Convenient for optional date filter fields where blank means "no filter".
        /// </summary>
        public static DateTime ParseOrMin(string dateString)
        {
            if (string.IsNullOrWhiteSpace(dateString)) return DateRange.MinValue;
            try   { return DateRange.ToDateTime(dateString); }
            catch { return DateRange.MinValue; }
        }

        /// <summary>
        /// Parse to DateTime or return <see cref="DateRange.MaxValue"/> silently.
        /// Used for the "to" side of open-ended date range filters.
        /// </summary>
        public static DateTime ParseOrMax(string dateString)
        {
            if (string.IsNullOrWhiteSpace(dateString)) return DateRange.MaxValue;
            try   { return DateRange.ToDateTime(dateString); }
            catch { return DateRange.MaxValue; }
        }
    }
}
