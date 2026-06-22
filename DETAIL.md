# C# ASP.NET ERP System — 技術詳細設計ドキュメント

## 1. プロジェクト背景と規模感

### 1.1 システム概要

日系SIer（東和テクノロジー株式会社）にて、大手ERPパッケージの保守・機能拡張に従事した。
本ERPは複数の大手製造業・流通業に導入されており、以下の主要モジュールを持つ。

- **財務会計**: 総勘定元帳 (GL)・売掛金 (AR)・買掛金 (AP)・固定資産
- **購買管理**: 発注・入荷・検収・仕入先管理
- **販売管理**: 受注・出荷・請求・得意先管理
- **在庫管理**: 倉庫・ロット・シリアル管理
- **人事給与**: 従業員マスタ・給与計算・社会保険

エンドユーザー数は各社1,000〜5,000名規模。
コードベースは C# / ASP.NET WebForms で構築されており、
共通ライブラリ (AllegroClassLibrary) が全モジュールから参照される。

### 1.2 担当プロジェクト

以下の管理番号に対応する改修を担当した（管理番号は脱感済み）。

| 種別 | 内容 |
|---|---|
| セキュリティ強化 | CSRF 対策トークン管理クラス実装 |
| 機能追加 | 多言語対応 Connection String 生成 |
| バグ修正 | WHERE句ビルダーの Null 安全性修正 |
| 機能追加 | ファイルアップロードハンドラー実装 |
| アーキテクチャ改善 | 三値ログシンク (EventLog/DB/File) の統合 |

---

## 2. システムアーキテクチャ

### 2.1 3層アーキテクチャ

```
┌─────────────────────────────────────────────────────────┐
│  Web 層 (ASP.NET WebForms)                              │
│  ├── .aspx / .aspx.cs (ページイベント駆動)               │
│  ├── HttpHandler (ファイルアップロード・帳票出力)          │
│  └── MasterPage (共通レイアウト・ナビゲーション)          │
│                                                         │
│  主要コントロール:                                        │
│  GridView / DetailsView / FormView / ObjectDataSource   │
└────────────────────────┬────────────────────────────────┘
                         │ BL 呼び出し (メソッド直接参照)
┌────────────────────────▼────────────────────────────────┐
│  BL 層 (Business Logic)                                  │
│  ├── 各モジュールの業務ルールクラス                        │
│  ├── 承認ワークフローエンジン                             │
│  └── 計算ロジック (税額・按分・外貨換算)                  │
└────────────────────────┬────────────────────────────────┘
                         │ DBAccess 経由
┌────────────────────────▼────────────────────────────────┐
│  DB 層 (AllegroClassLibrary)                             │
│  ├── DBAccess (Connection 管理・多会社対応)              │
│  ├── WherePhraseBuilder (動的 SQL 生成)                  │
│  └── ConvertDBData (型変換ヘルパー)                      │
│                                                         │
│  SQL Server 2016 / 2019                                 │
│  ├── 会社A スキーマ (COMP001)                           │
│  ├── 会社B スキーマ (COMP002)                           │
│  └── 共通マスタスキーマ (SHARED)                        │
└─────────────────────────────────────────────────────────┘
```

### 2.2 共通ライブラリ (AllegroClassLibrary) の位置づけ

AllegroClassLibrary は以下の責務を担う。

- **DBAccess**: 会社コードからSQL Server接続文字列を組み立て、コネクションを管理する
- **WherePhraseBuilder**: SQL WHERE句を流暢なAPIで構築する
- **TokenManager**: CSRF対策トークンの生成・検証・セッション管理
- **AllegroLog**: イベントログ・SQL Server・テキストファイルへのログ出力
- **MultiLanguage**: 多言語リソースの読み込みとキャッシュ
- **CommonData**: セッションコンテキスト (会社コード・ユーザーID・言語設定)
- **DateRange / DateValidator**: 日付範囲のバリデーション
- **AllegroException**: カスタム例外型と例外ラッパー

---

## 3. DBAccess — 多会社・多言語対応設計

### 3.1 設計要件

ERPは複数のクライアント企業に導入されており、
1つのデータベースサーバに複数会社のスキーマが同居する。
ユーザーがログイン時に選択した会社コードに応じて
動的に接続先スキーマを切り替える必要があった。

また、日本語・英語・中国語の3言語対応があり、
SQL Server の `Language` 設定を言語コードに応じて動的に変更する必要があった。

### 3.2 DBAccess 設計詳細

```csharp
namespace Enterprise.ERP.Data
{
    public class DBAccess
    {
        // 会社コード → スキーマ名マッピング
        private static readonly Dictionary<string, string> SchemaMap = new Dictionary<string, string>
        {
            ["COMP001"] = "dbo",
            ["COMP002"] = "company_b",
            // ...
        };

        // 会社コード + 言語コード → SQL Server Language 設定
        private static readonly Dictionary<string, string> LangMap = new Dictionary<string, string>
        {
            ["ja-JP"] = "Japanese",
            ["en-US"] = "English",
            ["zh-CN"] = "Simplified Chinese",
        };

        public static SqlConnection CreateConnection(string compCode, string cultureCode)
        {
            var schema   = SchemaMap[compCode];
            var language = LangMap.GetValueOrDefault(cultureCode, "Japanese");
            var baseConnStr = ConfigurationManager.ConnectionStrings["ERPBase"].ConnectionString;

            // SqlConnectionStringBuilder で安全に組み立て
            var builder = new SqlConnectionStringBuilder(baseConnStr)
            {
                InitialCatalog = schema,
                Language       = language,
            };

            var conn = new SqlConnection(builder.ConnectionString);
            conn.Open();
            return conn;
        }
    }
}
```

### 3.3 接続プールの管理

SQLConnection のオープン/クローズは using ステートメントで管理し、
ADO.NET の接続プールを有効活用する。

```csharp
// 典型的な使用パターン
using (var conn = DBAccess.CreateConnection(
           CommonData.CompCode,
           CommonData.CultureName))
{
    var cmd = new SqlCommand(sql, conn);
    // ... クエリ実行
}   // ここで Dispose が呼ばれ接続がプールに返却
```

---

## 4. WherePhraseBuilder — 動的 SQL 生成

### 4.1 設計思想

ASP.NET WebForms の検索画面では、ユーザーが入力した条件のみをWHERE句に含める
「動的WHERE句」が頻出する。従来の実装では以下のような条件分岐コードが氾濫していた。

```csharp
// 従来の問題あるコード例
string where = "WHERE 1=1 ";
if (!string.IsNullOrEmpty(txtName.Text))
    where += "AND Name LIKE '%" + txtName.Text + "%' ";  // SQLインジェクション危険!
if (ddlStatus.SelectedValue != "0")
    where += "AND Status = " + ddlStatus.SelectedValue + " ";
```

この実装には2つの問題がある。

1. **SQLインジェクション**: 文字列結合でSQLを生成している
2. **条件分岐の氾濫**: 条件が多いほどコードが読みにくくなる

### 4.2 WherePhraseBuilder の実装

```csharp
namespace Enterprise.ERP.Data
{
    public class WherePhraseBuilder
    {
        private readonly List<string> _conditions = new List<string>();
        private readonly List<SqlParameter> _parameters = new List<SqlParameter>();

        // 文字列条件の追加 (空文字列/nullは自動スキップ)
        public WherePhraseBuilder Add(string column, string value,
                                       string op = "LIKE")
        {
            if (string.IsNullOrWhiteSpace(value)) return this;

            var paramName = "@p" + _parameters.Count;
            _conditions.Add($"{column} {op} {paramName}");

            var paramValue = op == "LIKE" ? $"%{EscapeLike(value)}%" : value;
            _parameters.Add(new SqlParameter(paramName, paramValue));
            return this;
        }

        // 数値・コード条件の追加 (0/nullは自動スキップ)
        public WherePhraseBuilder AddCode(string column, string code)
        {
            if (string.IsNullOrWhiteSpace(code) || code == "0") return this;

            var paramName = "@p" + _parameters.Count;
            _conditions.Add($"{column} = {paramName}");
            _parameters.Add(new SqlParameter(paramName, code));
            return this;
        }

        // 日付範囲条件の追加
        public WherePhraseBuilder AddDateRange(string column,
                                                DateTime? from, DateTime? to)
        {
            if (from.HasValue)
            {
                var p = "@p" + _parameters.Count;
                _conditions.Add($"{column} >= {p}");
                _parameters.Add(new SqlParameter(p, from.Value));
            }
            if (to.HasValue)
            {
                var p = "@p" + _parameters.Count;
                _conditions.Add($"{column} <= {p}");
                _parameters.Add(new SqlParameter(p, to.Value));
            }
            return this;
        }

        // WHERE句文字列の生成
        public string Build()
        {
            if (_conditions.Count == 0) return string.Empty;
            return "WHERE " + string.Join(" AND ", _conditions);
        }

        // SqlCommand へのパラメーター設定
        public void ApplyParameters(SqlCommand cmd)
        {
            cmd.Parameters.AddRange(_parameters.ToArray());
        }

        // LIKE インジェクション対策 (%, _, [ のエスケープ)
        private static string EscapeLike(string value)
            => value.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]");
    }
}
```

### 4.3 使用例

```csharp
// 検索画面でのWherePhraseBuilderの使用
var builder = new WherePhraseBuilder()
    .Add("CustomerName", txtCustomerName.Text)     // 空ならスキップ
    .AddCode("Status", ddlStatus.SelectedValue)    // "0"ならスキップ
    .AddDateRange("OrderDate",
                  dpFrom.SelectedDate,
                  dpTo.SelectedDate)
    .AddCode("CompCode", CommonData.CompCode);     // 必ず付加

var sql = $"SELECT * FROM Orders {builder.Build()} ORDER BY OrderDate DESC";
using (var conn = DBAccess.CreateConnection(...))
using (var cmd  = new SqlCommand(sql, conn))
{
    builder.ApplyParameters(cmd);
    var reader = cmd.ExecuteReader();
    // ...
}
```

---

## 5. TokenManager — CSRF 対策

### 5.1 CSRF 攻撃の仕組みと対策

CSRF (Cross-Site Request Forgery) は悪意あるサイトから
被害者のセッションを使ってリクエストを送信する攻撃手法である。

```
攻撃シナリオ:
1. 被害者が ERPシステムにログイン (セッションCookie取得)
2. 被害者が攻撃者のサイトにアクセス
3. 攻撃者サイトが JS で ERP の /Transfer エンドポイントに POST を送信
4. ブラウザが自動的に ERP のセッションCookie を付加
5. ERP が被害者の操作として処理してしまう

対策 (Synchronizer Token Pattern):
1. GETリクエスト時にサーバーがランダムトークンを生成
2. フォームの hidden フィールドに埋め込む
3. POST受信時にトークンを検証
4. 攻撃者サイトは legitimate なトークンを取得できないため攻撃が失敗
```

### 5.2 TokenManager 実装

```csharp
namespace Enterprise.ERP.Security
{
    public static class TokenManager
    {
        private const string SessionKey = "CSRF_TOKEN";

        // 暗号論的に安全な乱数でトークンを生成
        public static string GenerateToken()
        {
            using (var rng = new RNGCryptoServiceProvider())
            {
                var bytes = new byte[32];    // 256ビット
                rng.GetBytes(bytes);
                var token = Convert.ToBase64String(bytes);

                // セッションに保存
                HttpContext.Current.Session[SessionKey] = token;
                return token;
            }
        }

        // フォームサブミット時の検証
        public static bool ValidateToken(string submittedToken)
        {
            if (string.IsNullOrEmpty(submittedToken)) return false;

            var sessionToken = HttpContext.Current.Session[SessionKey] as string;
            if (string.IsNullOrEmpty(sessionToken)) return false;

            // 定数時間比較でタイミング攻撃を防止
            return CryptographicEquals(sessionToken, submittedToken);
        }

        // タイミング攻撃対策: 文字列長に関わらず同一時間で比較
        private static bool CryptographicEquals(string a, string b)
        {
            if (a.Length != b.Length) return false;
            int result = 0;
            for (int i = 0; i < a.Length; i++)
                result |= a[i] ^ b[i];
            return result == 0;
        }

        // トークン使用後の無効化 (ワンタイム使用)
        public static void InvalidateToken()
        {
            HttpContext.Current.Session.Remove(SessionKey);
        }
    }
}
```

### 5.3 ASPX での使用例

```aspx
<%-- .aspx ファイル --%>
<asp:HiddenField ID="hfCsrfToken" runat="server" />

<%-- code-behind (.aspx.cs) --%>
protected void Page_Load(object sender, EventArgs e)
{
    if (!IsPostBack)
    {
        hfCsrfToken.Value = TokenManager.GenerateToken();
    }
}

protected void btnSubmit_Click(object sender, EventArgs e)
{
    if (!TokenManager.ValidateToken(hfCsrfToken.Value))
    {
        // CSRF 攻撃検出
        AllegroLog.WriteError("CSRF token validation failed", CommonData);
        Response.Redirect("/Error/Forbidden");
        return;
    }
    // 正規の処理へ
    TokenManager.InvalidateToken();   // ワンタイム使用
    ProcessSubmit();
}
```

---

## 6. AllegroLog — 三値ログシンク設計

### 6.1 設計要件

ERPの運用現場では以下の3つのログ参照ニーズがあった。

- **IT管理者**: Windows イベントビューアーでシステムエラーを確認
- **開発チーム**: SQL Server の LOG テーブルでアプリエラーを調査
- **運用チーム**: テキストファイルで日次バッチの実行ログを確認

これらを個別に管理するのではなく、1回の `AllegroLog.Write()` 呼び出しで
3つのシンクに書き込む設計を採用した。

### 6.2 実装詳細

```csharp
namespace Enterprise.ERP.Logging
{
    public static class AllegroLog
    {
        private static readonly string LogSource = "ERP";   // 脱感済み

        // 主要エントリポイント
        public static void Write(string message,
                                  ExceptionLevel level,
                                  CommonData context = null)
        {
            // Sink 1: Windows Event Log
            WriteToEventLog(message, level);

            // Sink 2: SQL Server LOG テーブル
            if (context != null)
                WriteToDatabase(message, level, context);

            // Sink 3: テキストファイル
            WriteToFile(message, level);
        }

        // EventLog: 重大度を EventLogEntryType にマップ
        private static void WriteToEventLog(string message, ExceptionLevel level)
        {
            try
            {
                if (!EventLog.SourceExists(LogSource))
                    EventLog.CreateEventSource(LogSource, "Application");

                var entryType = level switch
                {
                    ExceptionLevel.FatalError => EventLogEntryType.Error,
                    ExceptionLevel.Error      => EventLogEntryType.Error,
                    ExceptionLevel.Warning    => EventLogEntryType.Warning,
                    _                         => EventLogEntryType.Information,
                };
                EventLog.WriteEntry(LogSource, message, entryType);
            }
            catch { /* EventLogへの書き込み失敗は無視 */ }
        }

        // SQL Server: パラメータ化クエリでSQLインジェクション防止
        private static void WriteToDatabase(string message,
                                             ExceptionLevel level,
                                             CommonData context)
        {
            try
            {
                const string sql = @"
                    INSERT INTO LOG (CompCode, UserID, PageID, Level, Message, LogDate)
                    VALUES (@CompCode, @UserID, @PageID, @Level, @Message, GETDATE())";

                using (var conn = DBAccess.CreateConnection(context.CompCode, context.CultureName))
                using (var cmd  = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@CompCode", context.CompCode);
                    cmd.Parameters.AddWithValue("@UserID",   context.UserID);
                    cmd.Parameters.AddWithValue("@PageID",   context.PageID ?? "");
                    cmd.Parameters.AddWithValue("@Level",    (int)level);
                    cmd.Parameters.AddWithValue("@Message",  message);
                    cmd.ExecuteNonQuery();
                }
            }
            catch { /* DB書き込み失敗は無視 (ログ書き込み中の例外はループしない) */ }
        }

        // テキストファイル: スレッドセーフな書き込み
        private static readonly object _fileLock = new object();
        private static void WriteToFile(string message, ExceptionLevel level)
        {
            try
            {
                var logPath = Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory,
                    "Logs",
                    $"erp_{DateTime.Today:yyyyMMdd}.log");

                lock (_fileLock)
                {
                    File.AppendAllText(logPath,
                        $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{level}] {message}\n");
                }
            }
            catch { }
        }
    }
}
```

---

## 7. MultiLanguage — 多言語リソース管理

### 7.1 設計概要

```csharp
namespace Enterprise.ERP.Globalization
{
    public static class MultiLanguage
    {
        // スレッドセーフなキャッシュ (文化名 → リソース辞書)
        private static readonly Dictionary<string, ResourceManager> _cache
            = new Dictionary<string, ResourceManager>();
        private static readonly object _lock = new object();

        public static string GetString(string key, string cultureName)
        {
            var rm = GetResourceManager(cultureName);
            var result = rm.GetString(key, CultureInfo.GetCultureInfo(cultureName));
            return result ?? key;   // キーが見つからない場合はキーを返す (fallback)
        }

        private static ResourceManager GetResourceManager(string cultureName)
        {
            // 二重確認ロック (Double-Checked Locking) パターン
            if (_cache.TryGetValue(cultureName, out var cached)) return cached;

            lock (_lock)
            {
                if (_cache.TryGetValue(cultureName, out cached)) return cached;

                var culture = GetValidCulture(cultureName);
                var rm = new ResourceManager(
                    $"Enterprise.ERP.Resources.{culture}",
                    Assembly.GetExecutingAssembly());

                _cache[cultureName] = rm;
                return rm;
            }
        }

        // サポートされていない言語コードはデフォルト (ja-JP) にフォールバック
        private static string GetValidCulture(string cultureName)
        {
            return cultureName switch
            {
                "en-US" => "en-US",
                "zh-CN" => "zh-CN",
                "ja-JP" => "ja-JP",
                _       => "ja-JP",
            };
        }
    }
}
```

---

## 8. CommonData — セッションコンテキスト設計

### 8.1 設計思想

ERPの全画面で必要な「ログインユーザーの文脈」を
1つのオブジェクトに集約する。

```csharp
namespace Enterprise.ERP.Session
{
    [Serializable]
    public class CommonData
    {
        // 会社識別子 (接続先スキーマ決定に使用)
        public string CompCode    { get; set; }

        // ユーザー情報 (ログ・監査証跡に使用)
        public string UserID      { get; set; }
        public string UserName    { get; set; }

        // 現在表示中の画面 (ログ・CSRF検証に使用)
        public string PageID      { get; set; }

        // グローバリゼーション設定
        public string CultureName { get; set; }   // "ja-JP" / "en-US" / "zh-CN"

        // セッションへの保存・取得
        public static CommonData Current
        {
            get => HttpContext.Current.Session["CommonData"] as CommonData;
            set => HttpContext.Current.Session["CommonData"] = value;
        }
    }
}
```

### 8.2 ログイン時の初期化

```csharp
// ログイン成功後の CommonData 初期化
CommonData.Current = new CommonData
{
    CompCode    = selectedCompanyCode,
    UserID      = authenticatedUserId,
    UserName    = authenticatedUserName,
    CultureName = Thread.CurrentThread.CurrentUICulture.Name,
    PageID      = null,   // 各画面で設定
};
```

---

## 9. DateRange / DateValidator 設計

### 9.1 DateRange

```csharp
// 使用例: 会計期間バリデーション
var range = new DateRange("20240401", "20250331");  // FY2024
if (!range.Contains(targetDate))
    throw new AllegroException("対象日付が会計期間外です", ExceptionLevel.Warning, CommonData.Current);
```

ポイント:
- 8桁コンパクト形式 (`yyyyMMdd`)、区切り文字あり形式 (`yyyy/MM/dd`, `yyyy-MM-dd`)、
  2桁年形式 (`YY/MM/DD`) を自動判別してパース
- 2桁年の世紀ピボット (50以上→1900年代、50未満→2000年代)
- `Clamp(date)` メソッドで範囲外の日付を境界値に丸める

### 9.2 DateValidator

```csharp
// バリデーションエラーメッセージキーの out 引数パターン
if (!DateValidator.IsValidRange(fromDate, toDate, out string errorKey))
{
    var errorMsg = MultiLanguage.GetString(errorKey, CommonData.Current.CultureName);
    ShowError(errorMsg);
    return;
}
```

---

## 10. AllegroException — カスタム例外設計

### 10.1 設計意図

標準の `Exception` クラスをスローするだけでは、
ログ出力に必要な `CommonData` コンテキストが伝搬しない。
`AllegroException` はこれを解決するために設計した。

```csharp
namespace Enterprise.ERP.Exceptions
{
    [Serializable]
    public class AllegroException : Exception
    {
        public CommonData Context { get; }
        public ExceptionLevel Level { get; }

        public AllegroException(string message,
                                 ExceptionLevel level,
                                 CommonData context,
                                 Exception innerException = null)
            : base(message, innerException)
        {
            Level   = level;
            Context = context;

            // 生成時に自動的にログ記録
            AllegroLog.Write(message, level, context);
        }

        // ファクトリメソッド: 既存例外をラップして再スロー
        public static AllegroException WrapAndLog(Exception ex,
                                                    CommonData context)
        {
            return new AllegroException(
                $"Unexpected error: {ex.Message}",
                ExceptionLevel.Error,
                context,
                ex);
        }
    }
}
```

---

## 11. 面接深掘り Q&A

### Q: ASP.NET WebForms の ViewState 管理はどう行ったか？

> ViewState はページのコントロール状態をBase64エンコードしてhiddenフィールドに
> 格納するため、データ量が多いGridViewではHTMLが肥大化する問題があった。
> 対策として: (1) GridView の EnableViewState=false を基本とし
> 必要なコントロールのみ有効化、(2) セッションに状態を保存して
> ViewState を最小化するカスタムPageStatePresisterを実装した。

### Q: WherePhraseBuilder で LIKE インジェクションを防いだ理由は？

> 通常のSQLパラメータ化クエリはSQLインジェクションを防ぐが、
> LIKE のワイルドカード文字 (%, _, [) はパラメータ化後も機能する。
> 例えばユーザーが「%」を入力すると全件一致になる。
> EscapeLike() でこれらをエスケープすることで
> ユーザー入力が意図しない全件マッチをしないよう制御した。

### Q: スレッドセーフな実装として二重確認ロックを使った理由は？

> ASP.NET は1リクエスト=1スレッドで処理されるため、
> 複数のリクエストが同時に初回アクセスするとキャッシュの初期化が競合する。
> `lock` だけでは常にロックを取得するオーバーヘッドがある。
> 二重確認ロックはロック取得前にキャッシュを確認し、
> 初回のみロックを取得するため初期化後はロックオーバーヘッドがない。
