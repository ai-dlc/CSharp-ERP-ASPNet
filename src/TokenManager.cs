// TokenManager.cs — CSRF token management for ASP.NET WebForms
// Generates cryptographically random tokens per page, validates on postback.
// Protects against Cross-Site Request Forgery attacks.

using System;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.UI;

namespace Enterprise.ERP.Web
{
    /// <summary>
    /// Manages per-page CSRF tokens embedded as hidden fields.
    /// </summary>
    public static class TokenManager
    {
        public static readonly string HiddenFieldName = "__token";
        private static readonly object TokenObject = new object();

        private static string EmbeddedToken =>
            IsPostBack
                ? Request.Form[HiddenFieldName]
                : Request.QueryString[HiddenFieldName];

        private static bool IsPostBack
        {
            get
            {
                var page = HttpContext.Current.CurrentHandler as Page;
                return (page != null) && page.IsPostBack;
            }
        }

        private static HttpRequest Request => HttpContext.Current.Request;
        private static HttpResponse Response => HttpContext.Current.Response;

        /// <summary>
        /// Issues a new token for the current session and returns the hidden field HTML.
        /// </summary>
        public static string IssueToken()
        {
            string token = GenerateToken();
            StoreToken(token);
            return $"<input type=\"hidden\" name=\"{HiddenFieldName}\" value=\"{token}\" />";
        }

        /// <summary>
        /// Validates the token embedded in the request against the session-stored token.
        /// Throws on mismatch (CSRF detected).
        /// </summary>
        public static void ValidateToken()
        {
            string sessionToken = GetSessionToken();
            if (string.IsNullOrEmpty(EmbeddedToken) || EmbeddedToken != sessionToken)
            {
                throw new InvalidOperationException("Token validation failed. Possible CSRF attack.");
            }
        }

        private static string GenerateToken()
        {
            using var rng = new RNGCryptoServiceProvider();
            byte[] data = new byte[32];
            rng.GetBytes(data);
            return Convert.ToBase64String(data);
        }

        private static void StoreToken(string token)
        {
            HttpContext.Current.Session[HiddenFieldName] = token;
        }

        private static string GetSessionToken()
        {
            return HttpContext.Current.Session[HiddenFieldName] as string ?? string.Empty;
        }
    }
}
