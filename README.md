# C# ASP.NET ERP System (Web Application)

## プロジェクト概要

日系SIerが開発・保守する大規模ERPシステムの共通ライブラリ（ClassLibrary）の改修・機能追加。  
財務（AR/AP）、購買、販売など複数モジュールをASP.NET WebForms上で運用するオンプレERP。  
多言語対応（日/英/他）・多会社対応を基盤機能として持つ。

## 技術スタック

- **言語**: C# .NET Framework 4.x
- **フレームワーク**: ASP.NET WebForms
- **DB**: SQL Server（多会社スキーマ分離）
- **アーキテクチャ**: 3層構造（Web層 / BL層 / DB層）
- **セキュリティ**: CSRF Token管理、セッション管理
- **レポート**: RDLC / CrystalReports

## 担当内容

- 共通ライブラリ（AllegroClassLibrary）の機能拡張・バグ修正
- SQL WHERE句ビルダー（WherePhraseBuilder）の多言語・多条件対応強化
- CSRF対策トークン管理クラス（TokenManager）のセキュリティ強化（管理番号B27167）
- DBアクセスクラスの多言語Connection String生成ロジック追加（管理番号K24546）
- ファイルアップロードハンドラ（FileUploadHandler）実装
- 財務モジュール（AR/AP）検索オプションクラス設計

## 核心実装ポイント

### CSRF対策 (TokenManager)
RNGCryptoServiceProvider で生成した32バイトのランダムトークンをセッションに保持し、  
ポストバック時に照合することでCSRF攻撃を防御。

### SQL WHERE句ビルダー
流暢なAPIで条件を蓄積し、ANDで結合したWHERE句を生成。  
空文字列を自動スキップすることで呼び出し側の条件分岐を不要にし、  
Null安全なSQL文字列エスケープを提供。

### 多会社・多言語対応
会社コードからConnection StringとスキーマNameを動的に解決する設計。  
言語コードに応じたSQL Server Language設定を付加。

## 面接話術

> 「大規模ERPの共通ライブラリを担当し、SQL WHERE句を流暢なAPIで構築する  
> WherePhraseBuilderや、CSRF対策のTokenManagerを実装しました。  
> 多会社・多言語対応が必要なエンタープライズ環境で、  
> 保守性と安全性を両立した設計を経験しました。」

## 保留コードファイル一覧

| ファイル | 内容 |
|---|---|
| 01_DBAccess.cs | DB接続文字列管理（多会社・多言語対応） |
| 02_WherePhraseBuilder.cs | SQL WHERE句ビルダー（流暢API） |
| 03_TokenManager.cs | CSRFトークン管理（セキュリティ強化） |
