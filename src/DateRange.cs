// ERP Framework — Date Range Utilities
// Provides safe date parsing for multi-locale ERP input fields.
// Handles YYYYMMDD (8-digit compact), YYYY/MM/DD, YYYY-MM-DD, and YY/MM/DD formats.
// Clamps parsed dates to [1900-01-01, 9998-12-31] as the system-wide valid range.

using System;

namespace Enterprise.ERP
{
    /// <summary>
    /// Date range validation and conversion for ERP input fields. Sealed; use static methods only.
    /// </summary>
    public sealed class DateRange
    {
        /// <summary>System-wide minimum valid date (1900/01/01).</summary>
        public static readonly DateTime MinValue = new DateTime(1900, 1, 1);

        /// <summary>System-wide maximum valid date (9998/12/31).</summary>
        public static readonly DateTime MaxValue = new DateTime(9998, 12, 31);

        private DateRange() { }

        private static DateTime DefaultValue
        {
            get { throw new FormatException(MultiLanguage.Get("CM_AM001292")); }
        }

        /// <summary>
        /// Parse a string to DateTime. Throws <see cref="FormatException"/> on invalid input.
        /// Accepts: YYYYMMDD, YYYY/MM/DD, YYYY-MM-DD, YYYY.MM.DD, YY/MM/DD (pivot year 2050).
        /// </summary>
        public static DateTime ToDateTime(string s)
        {
            if (s == null)
                throw new ArgumentNullException("s", MultiLanguage.Get("CM_AM001376"));
            if (s.Length == 0)
                return DefaultValue;

            string[] parts = s.Split(new char[] { '/', '-', '.' }, 3);

            if (parts.Length == 1 && s.Length == 8)
            {
                // Compact 8-digit: YYYYMMDD
                for (int i = 0; i < 8; i++)
                    if (s[i] < '0' || '9' < s[i]) return DefaultValue;

                int year = int.Parse(s.Substring(0, 4));
                try
                {
                    var result = new DateTime(year, int.Parse(s.Substring(4, 2)), int.Parse(s.Substring(6, 2)));
                    return Clamp(result, year);
                }
                catch (ArgumentOutOfRangeException) { return DefaultValue; }
            }

            if (parts.Length == 3)
            {
                foreach (string part in parts)
                    foreach (char c in part)
                        if (c < '0' || '9' < c) return DefaultValue;

                int year = int.Parse(parts[0]);

                switch (parts[0].Length)
                {
                    case 2:
                        year += (year < 50 ? 2000 : 1900);  // Pivot year: 00-49 → 2000s, 50-99 → 1900s
                        try { return new DateTime(year, int.Parse(parts[1]), int.Parse(parts[2])); }
                        catch (ArgumentOutOfRangeException) { return DefaultValue; }

                    case 4:
                        try
                        {
                            var result = new DateTime(year, int.Parse(parts[1]), int.Parse(parts[2]));
                            return Clamp(result, year);
                        }
                        catch (ArgumentOutOfRangeException) { return DefaultValue; }
                }
            }

            return DefaultValue;
        }

        /// <summary>
        /// Like <see cref="ToDateTime"/> but returns <see cref="DateTime.MinValue"/> instead of throwing.
        /// </summary>
        internal static DateTime ToDateTimeNoException(string s)
        {
            try { return ToDateTime(s); }
            catch { return DateTime.MinValue; }
        }

        private static DateTime Clamp(DateTime dt, int year)
        {
            if (year < 1900) return new DateTime(1900, 1, 1);
            if (year > 9998) return new DateTime(9998, 12, 31);
            return dt;
        }
    }
}
