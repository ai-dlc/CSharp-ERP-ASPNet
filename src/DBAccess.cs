// DBAccess.cs — Database connection string management
// Part of enterprise ERP system common library (ASP.NET WebForms)
// Multi-language and multi-company support

using System;
using System.Data.SqlClient;
using System.Text;

namespace Enterprise.ERP.BL.SqlClient
{
    /// <summary>
    /// Provides common functionality for SQL Server connection strings and schema information.
    /// This class cannot be inherited.
    /// </summary>
    public sealed class DBAccess
    {
        private DBAccess() { }

        /// <summary>
        /// Returns a connection string with language setting appended.
        /// </summary>
        public static string GetConnectionString(CommonData commonData)
        {
            if (commonData == null) throw new ArgumentException();
            string langSuffix = "Language=" + GetConnectionLanguageString(commonData) + ";";
            return GetConnectionString(commonData.CompCode) + langSuffix;
        }

        /// <summary>
        /// Returns the connection string for the given company code.
        /// </summary>
        public static string GetConnectionString(string companyCode)
        {
            if (companyCode == null) throw new ArgumentException();
            return MyComp.GetConnectionString(companyCode);
        }

        /// <summary>
        /// Returns the database schema name for the given company code.
        /// </summary>
        public static string GetSchemaName(string companyCode)
        {
            if (companyCode == null) throw new ArgumentException();
            return MyComp.GetSchemaName(companyCode);
        }

        private static string GetConnectionLanguageString(CommonData commonData)
        {
            return MultiLanguage.GetConnectionLanguage(commonData.LangCode);
        }
    }
}
