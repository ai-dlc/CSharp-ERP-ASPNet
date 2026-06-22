// ERP Framework — Database Type Conversion Helpers
// Converts .NET types to SQL-safe values:
//   null-safe NVarChar (empty string → DBNull)
//   DateTime → yyyyMMdd string for legacy char columns
//   numeric clamping for decimal parameters

using System;

namespace Enterprise.ERP.BL.SqlClient
{
    /// <summary>
    /// Helper methods for mapping .NET values to SQL parameter values.
    /// All methods are null-safe and return DBNull.Value where appropriate.
    /// </summary>
    public static class ConvertDBData
    {
        /// <summary>Convert string to NVarChar-safe object. Empty string → DBNull.</summary>
        public static object ToNVarChar(string value)
            => string.IsNullOrEmpty(value) ? (object)DBNull.Value : value;

        /// <summary>Convert string; preserve empty string as "" (not DBNull) for NOT NULL columns.</summary>
        public static object ToNVarCharNotNull(string value)
            => value ?? string.Empty;

        /// <summary>Convert DateTime to yyyyMMdd string for CHAR(8) date columns.</summary>
        public static object ToDateChar(DateTime? value)
            => value.HasValue ? (object)value.Value.ToString("yyyyMMdd") : DBNull.Value;

        /// <summary>Convert DateTime to yyyyMMdd string, returning empty string for null.</summary>
        public static string ToDateString(DateTime? value)
            => value.HasValue ? value.Value.ToString("yyyyMMdd") : string.Empty;

        /// <summary>Convert bool to "1"/"0" for BIT-mapped NVARCHAR columns.</summary>
        public static object ToBitChar(bool? value)
            => value.HasValue ? (object)(value.Value ? "1" : "0") : DBNull.Value;

        /// <summary>Convert decimal for parameterized INSERT/UPDATE. Null → DBNull.</summary>
        public static object ToDecimal(decimal? value)
            => value.HasValue ? (object)value.Value : DBNull.Value;

        /// <summary>Convert int. Null or zero depending on context.</summary>
        public static object ToInt(int? value)
            => value.HasValue ? (object)value.Value : DBNull.Value;

        /// <summary>
        /// Parse a yyyyMMdd string back to DateTime?.
        /// Returns null on empty / whitespace / invalid format.
        /// </summary>
        public static DateTime? FromDateChar(string value)
        {
            if (string.IsNullOrWhiteSpace(value) || value.Length != 8) return null;
            try
            {
                return new DateTime(
                    int.Parse(value.Substring(0, 4)),
                    int.Parse(value.Substring(4, 2)),
                    int.Parse(value.Substring(6, 2))
                );
            }
            catch
            {
                return null;
            }
        }
    }
}
