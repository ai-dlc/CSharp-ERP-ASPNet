# C# ASP.NET ERP System — Common Library POC

## Project Overview / プロジェクト概要 / 项目简介

**English**  
Common library (ClassLibrary) development for a large-scale ERP system built on ASP.NET WebForms.  
Covers modules including Finance (AR/AP), Procurement, and Sales, with built-in multi-language and multi-company support.  
Key deliverables: CSRF token management, SQL WHERE-clause builder, and multilingual DB connection string resolution.

**日本語**  
ASP.NET WebForms 上で動作する大規模 ERP システムの共通ライブラリ（ClassLibrary）の改修・機能追加。  
財務（AR/AP）・購買・販売など複数モジュールをカバーし、多言語・多会社対応を基盤機能として持つ。  
主要成果物：CSRF トークン管理、SQL WHERE 句ビルダー、多言語 DB 接続文字列解決。

**中文**  
基于 ASP.NET WebForms 的大型 ERP 系统公共类库（ClassLibrary）开发与改造。  
涵盖财务（AR/AP）、采购、销售等多个模块，内置多语言和多公司支持。  
主要成果：CSRF Token 管理、SQL WHERE 子句构建器、多语言数据库连接字符串解析。

## Tech Stack / 技術スタック / 技术栈

- **Language / 言語 / 语言**: C# .NET Framework 4.x
- **Framework / フレームワーク / 框架**: ASP.NET WebForms
- **DB**: SQL Server (multi-company schema isolation / 多会社スキーマ分離 / 多公司Schema隔离)
- **Architecture / アーキテクチャ / 架构**: 3-tier (Web / BL / DB)
- **Security / セキュリティ / 安全**: CSRF Token management, Session management
- **Reporting / レポート / 报表**: RDLC / CrystalReports

## Key Implementation / 核心実装ポイント / 核心实现

### CSRF Protection (TokenManager)
32-byte random token generated via `RNGCryptoServiceProvider`, stored in session, and validated on postback to prevent CSRF attacks.  
RNGCryptoServiceProvider で生成した 32 バイトのランダムトークンをセッションに保持し、ポストバック時に照合。  
使用 `RNGCryptoServiceProvider` 生成 32 字节随机 Token，存入 Session 并在回发时校验，防御 CSRF 攻击。

### SQL WHERE-clause Builder
Fluent API accumulates conditions and joins them with AND — empty strings are auto-skipped, eliminating branch logic at the call site.  
流暢な API で条件を蓄積し AND 結合、空文字列を自動スキップ。  
流式 API 累积查询条件，自动跳过空字符串，消除调用侧的条件分支逻辑。

### Multi-company / Multi-language DB Resolution
Company code dynamically resolves to Connection String and schema name; SQL Server Language is set according to the language code.  
会社コードから Connection String とスキーマ名を動的解決、言語コードに応じた SQL Server Language を付加。  
根据公司代码动态解析连接字符串和 Schema，并根据语言代码设置 SQL Server Language。

## Source Files / 保留コードファイル一覧 / 源码文件

| File | Description |
|---|---|
| `src/DBAccess.cs` | DB connection string management (multi-company, multi-language) |
| `src/WherePhraseBuilder.cs` | SQL WHERE-clause builder (fluent API) |
| `src/TokenManager.cs` | CSRF token management (security hardening) |
