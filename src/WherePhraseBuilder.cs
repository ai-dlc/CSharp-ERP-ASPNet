// WherePhraseBuilder.cs — SQL WHERE clause builder
// Provides a fluent API for constructing parameterized WHERE clauses.
// Supports string/numeric/date range conditions; all conditions joined by AND.

using System;
using System.Data;
using System.Text;

namespace Enterprise.ERP.BL.SqlClient
{
    /// <summary>
    /// Builds SQL WHERE clauses by accumulating filter conditions (AND-joined).
    /// </summary>
    public sealed class WherePhraseBuilder
    {
        private StringBuilder wherePhrase;

        public WherePhraseBuilder() : this(64) { }

        public WherePhraseBuilder(int capacity)
        {
            wherePhrase = new StringBuilder(capacity);
        }

        public WherePhraseBuilder(string columnName, SearchOperator op, string expression) : this()
        {
            if (expression == null) throw new ArgumentNullException(nameof(expression));
            if (expression.Length != 0) AddFilter(columnName, op, expression);
        }

        /// <summary>
        /// Appends a string-based filter condition.
        /// Empty expressions are silently ignored (no condition added).
        /// </summary>
        public WherePhraseBuilder AddFilter(string columnName, SearchOperator op, string expression)
        {
            if (string.IsNullOrEmpty(expression)) return this;
            AppendAnd();
            wherePhrase.AppendFormat("{0} {1} '{2}'", columnName, ToOperatorString(op), EscapeSql(expression));
            return this;
        }

        /// <summary>
        /// Appends a numeric filter condition.
        /// </summary>
        public WherePhraseBuilder AddFilter(string columnName, SearchOperator op, decimal value)
        {
            AppendAnd();
            wherePhrase.AppendFormat("{0} {1} {2}", columnName, ToOperatorString(op), value);
            return this;
        }

        /// <summary>
        /// Appends a date range condition (BETWEEN startDate AND endDate).
        /// </summary>
        public WherePhraseBuilder AddDateRange(string columnName, DateTime? startDate, DateTime? endDate)
        {
            if (startDate.HasValue)
                wherePhrase.AppendFormat("{0}{1} >= '{2:yyyy-MM-dd}'", WhereOrAnd(), columnName, startDate.Value);
            if (endDate.HasValue)
                wherePhrase.AppendFormat("{0}{1} <= '{2:yyyy-MM-dd}'", WhereOrAnd(), columnName, endDate.Value);
            return this;
        }

        /// <summary>Appends raw SQL fragment (use with caution — caller is responsible for injection safety).</summary>
        public WherePhraseBuilder Append(string rawSql)
        {
            if (!string.IsNullOrEmpty(rawSql))
            {
                AppendAnd();
                wherePhrase.Append(rawSql);
            }
            return this;
        }

        public override string ToString()
        {
            return wherePhrase.Length > 0 ? "WHERE " + wherePhrase : string.Empty;
        }

        private void AppendAnd()
        {
            if (wherePhrase.Length > 0) wherePhrase.Append(" AND ");
        }

        private string WhereOrAnd() => wherePhrase.Length == 0 ? string.Empty : " AND ";

        private static string ToOperatorString(SearchOperator op)
        {
            return op switch
            {
                SearchOperator.Equal => "=",
                SearchOperator.NotEqual => "<>",
                SearchOperator.GreaterThan => ">",
                SearchOperator.GreaterThanEqual => ">=",
                SearchOperator.LessThan => "<",
                SearchOperator.LessThanEqual => "<=",
                _ => "=",
            };
        }

        private static string EscapeSql(string s) => s.Replace("'", "''");
    }
}
