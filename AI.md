# AI.md - .NET Core 開発環境

## プロジェクト概要
- **構成**: Next.js（クライアント） + .NET Core Web API（サーバー） + Nginx + PostgreSQL
- **環境**: Windows, PowerShell, Docker Compose
- **ルール**: テストは AI.test.md 参照。設計・セキュリティの懸念・更新はこのファイルに記載する。

---

## Docker Compose 構成

| サービス | イメージ/ビルド | 役割 |
|----------|-----------------|------|
| client | ./client (Next.js) | フロントエンド。standalone ビルドで 3000 で待受 |
| api | ./server (.NET 8 Web API) | バックエンド API。8080 で待受 |
| nginx | nginx:alpine | リバースプロキシ。80 で待受。/ → client、/api → api |
| db | postgres:16-alpine | PostgreSQL。5432。永続化は volume postgres_data |

### 起動
```powershell
cd c:\workspace\.netcore
docker compose up -d --build
```
- ブラウザ: http://localhost （Next.js）
- API: http://localhost/api/weatherforecast
- Swagger: http://localhost/swagger（API の OpenAPI UI）

### 環境変数
- `DB_PASSWORD`: PostgreSQL のパスワード（未設定時は `apppass`）
- 本番では `.env` に `DB_PASSWORD` を設定し、`.env` を git に含めないこと。

### DB 接続文字列（API から）
- `Host=db;Port=5432;Database=appdb;Username=appuser;Password=<DB_PASSWORD>`
- 今後 EF Core を入れる場合はこの接続文字列を `ConnectionStrings__DefaultConnection` で使用する。

---

## ディレクトリ
- `client/` … Next.js（pnpm）。`NEXT_PUBLIC_API_URL=http://localhost/api` で API を参照。
- `server/` … .NET 8 Web API。ルートプレフィックス `api`。
- `nginx/` … nginx.conf のみ。

---

## 学習・開発方針（参照）
- C# 構文・NestJS/Remix 経験を前提に、ASP.NET Core の DI・コントローラー・EF Core の順で学習する方針は別ドキュメントを参照。

---

## 日記アプリ設計（就活用デモ）

### 1. システム概要
- **目的**: 就活で画面を見せられる、簡易な「画像付き日記」Web アプリ。
- **想定ユーザー**: 自分のみ（ログインなし）。面接では自分が操作して見せる。
- **機能概要**:
  - 日記の**作成**（タイトル + 本文テキスト + 画像1枚）
  - 日記の**一覧表示**
  - 日記の**詳細表示**（画像込み）
- **構成**:
  - フロント: Next.js（`client/`）
  - API: ASP.NET Core Web API（`server/`）
  - DB: PostgreSQL（docker-compose の `db` サービス）
  - オブジェクトストレージ: AWS S3（画像アップロード・配信）
  - リバースプロキシ: Nginx（`/` → client, `/api` → api）

### 2. ユースケース
- **UC-1: 日記作成**
  - 画面で「タイトル」「本文」「画像ファイル」を入力・選択し、「保存」を押す。
  - フロントが API に multipart/form-data で POST。
  - API が画像を S3 に保存し、DB に日記レコードを保存。
- **UC-2: 日記一覧閲覧**
  - トップページアクセス時に API から最新 N 件を取得。
  - タイトル・作成日時・サムネイル（あれば）を一覧表示。
- **UC-3: 日記詳細閲覧**
  - 一覧から 1 件選択すると詳細ページへ遷移。
  - API から本文・画像 URL を取得し表示。

### 3. データ設計

#### 3.1 テーブル（PostgreSQL）
- **`diaries`**
  - `id` (UUID, PK)
  - `title` (varchar(200), not null)
  - `body` (text, not null)
  - `image_url` (text, not null) … S3 のオブジェクト URL or パス
  - `image_key` (text, not null) … `s3://` 上のキー（削除・移動用）
  - `created_at` (timestamp with time zone, not null, default now)

※ ログインがないため user_id は持たない（将来的にマルチユーザー対応する場合は追加）。

#### 3.2 S3 バケット設計
- **バケット例**: `my-diary-images-<アカウントID or ユニーク文字列>`
- **キー構造**:
  - `diaries/{yyyy}/{MM}/{dd}/{diaryId}/{uuid}.jpg`
- **公開方法（簡易案）**:
  - バケットは**非公開**とし、`GetObject` だけを API サーバーの IAM ロール / ユーザーに付与。
  - 学習段階では **「オブジェクトをパブリック読み取り可」** にして、`https://<bucket>.s3.amazonaws.com/...` で直接配信してもよい（就活デモ用）。

### 4. API 設計（サーバー: ASP.NET Core）

- **ベース URL**: `/api`
- **エンドポイント**:
  - **POST `/api/diaries`**
    - 用途: 日記作成（C: Create）
    - リクエスト: `multipart/form-data`
      - `title` (string, required)
      - `body` (string, required)
      - `image` (file, required, jpeg/png)
    - レスポンス: `201 Created` + 作成された日記 DTO (id, title, body, imageUrl, createdAt)
  - **GET `/api/diaries`**
    - 用途: 日記一覧取得（R: Read 多件）
    - クエリ: `?page=1&pageSize=10`（任意）
    - レスポンス: 日記 DTO の配列 + ページ情報
  - **GET `/api/diaries/{id}`**
    - 用途: 日記詳細取得（R: Read 単件）
    - レスポンス: 単一の日記 DTO
  - **PUT `/api/diaries/{id}`**
    - 用途: 日記更新（U: Update）
    - 概要: タイトル・本文の変更、および画像差し替え（画像は任意）
    - リクエスト: `multipart/form-data`
      - `title` (string, required)
      - `body` (string, required)
      - `image` (file, optional, jpeg/png) … 指定された場合は既存画像を置き換え
    - レスポンス: `200 OK` + 更新後の日記 DTO
  - **DELETE `/api/diaries/{id}`**
    - 用途: 日記削除（D: Delete, ここでは物理削除）
    - 概要: DB の日記行削除 + S3 上の画像削除
    - レスポンス: `204 No Content`

※ 認証なしの想定だが、将来 JWT 認証等を入れられるよう、Controller 層で責務を分離。

### 5. フロントエンド設計（Next.js）

- **ページ構成（App Router 前提）**
  - `/` … 日記一覧ページ
  - `/diaries/new` … 日記作成フォーム
  - `/diaries/[id]` … 日記詳細ページ
- **API 呼び出し**
  - ベース URL: `process.env.NEXT_PUBLIC_API_URL`（docker-compose では `http://localhost/api`）
  - fetch / React Query などで通信（最初は素の fetch でOK）。
- **バリデーション**
  - 最低限: タイトル・本文は空でないこと、画像ファイルは画像 MIME タイプであること。

### 6. AWS / インフラ観点

- **S3**
  - 画像アップロード時に .NET API が AWS SDK for .NET 経由でアップロード。
  - バケット名・リージョン・認証情報は環境変数 / 構成ファイルから取得。
- **IAM（シンプル案）**
  - 開発・就活用のため、アクセストークン（アクセスキー/シークレットキー）を Docker 環境へ注入。
  - 権限は対象バケットの `s3:PutObject`, `s3:GetObject`, `s3:DeleteObject` に限定。
- **本番を意識した注意点**
  - 認証情報は `.env`・AWS Systems Manager Parameter Store・Secrets Manager 等で管理し、コードに直書きしない。
  - 就活では「今回は簡易のためアクセスキーをローカル環境に置いているが、本番なら〜」と説明できるようにしておく。

### 7. セキュリティ・非機能

- **入力バリデーション**
  - タイトル・本文の長さ制限（タイトル 200 文字、本文 10,000 文字など）。
  - 画像サイズ（例: 5MB まで）と拡張子 / Content-Type チェック。
- **エラーハンドリング**
  - API では一貫したエラーレスポンス形式（例: `{ message, code }`）を返す。
  - S3 アップロード失敗時は DB ロールバック。
- **パフォーマンス / コスト**
  - 就活用のため、トラフィックは小さい想定。CloudFront やサムネイル生成は後回し。

### 8. 今後の拡張余地（就活で話せるポイント）

- ユーザー認証（Cognito 連携 / 独自 JWT）を追加してマルチユーザー化。
- CloudFront + S3 での CDN 配信、画像のリサイズ・サムネイル生成（Lambda 等）。
- 日記のタグ付け・検索機能（タイトル・本文・期間で絞り込み）。

---

### 9. API 詳細仕様（リクエスト / レスポンス例）

#### 9.1 共通
- **ベース URL**: `http://localhost/api`
- **共通レスポンス（エラー時）**
  - 例: バリデーションエラー
    ```json
    {
      "message": "タイトルは必須です。",
      "code": "VALIDATION_ERROR",
      "details": {
        "title": ["タイトルを入力してください。"]
      }
    }
    ```

#### 9.2 POST /api/diaries（日記作成）

- **概要**: タイトル + 本文 + 画像1枚を登録し、S3 に画像を保存、DB にメタデータを保存。
- **リクエスト**
  - メソッド: `POST`
  - パス: `/api/diaries`
  - ヘッダ: `Content-Type: multipart/form-data`
  - ボディ (multipart フィールド例):
    - `title`: `今日は.NETを触った`
    - `body`: `ASP.NET Core と S3 連携を試した。Docker で全部動かせるようにした。`
    - `image`: `diary-2026-03-01.jpg` (JPEG)
- **cURL サンプル**
  ```bash
  curl -X POST http://localhost/api/diaries ^
    -F "title=今日は.NETを触った" ^
    -F "body=ASP.NET Core と S3 連携を試した。" ^
    -F "image=@C:/path/to/diary.jpg;type=image/jpeg"
  ```
- **成功レスポンス (201 Created)**
  ```json
  {
    "id": "f9e2a8b0-4b3c-4c89-8ad5-0e3d1f7a1234",
    "title": "今日は.NETを触った",
    "body": "ASP.NET Core と S3 連携を試した。Docker で全部動かせるようにした。",
    "imageUrl": "https://my-diary-images-xxxx.s3.amazonaws.com/diaries/2026/03/01/f9e2a8b0-.../main.jpg",
    "createdAt": "2026-03-01T12:34:56.789Z"
  }
  ```
- **バリデーションエラー例 (400 Bad Request)**
  ```json
  {
    "message": "入力に誤りがあります。",
    "code": "VALIDATION_ERROR",
    "details": {
      "title": ["タイトルは200文字以内で入力してください。"],
      "image": ["画像ファイルは必須です。"]
    }
  }
  ```

#### 9.3 GET /api/diaries（日記一覧）

- **概要**: 日記を作成日の降順でページング取得。
- **リクエスト**
  - メソッド: `GET`
  - パス: `/api/diaries`
  - クエリパラメータ:
    - `page` (任意, デフォルト 1)
    - `pageSize` (任意, デフォルト 10, 最大 50 想定)
- **例**
  - `GET /api/diaries?page=1&pageSize=5`
- **成功レスポンス (200 OK)**
  ```json
  {
    "items": [
      {
        "id": "f9e2a8b0-4b3c-4c89-8ad5-0e3d1f7a1234",
        "title": "今日は.NETを触った",
        "excerpt": "ASP.NET Core と S3 連携を試した。Docker で全部動かせるようにした。",
        "imageUrl": "https://my-diary-images-xxxx.s3.amazonaws.com/diaries/2026/03/01/f9e2a8b0-.../main.jpg",
        "createdAt": "2026-03-01T12:34:56.789Z"
      },
      {
        "id": "7f3b1a22-0f9c-4b7a-9c44-2a1e5c3d5678",
        "title": "Next.js をアップデートした",
        "excerpt": "Next 16 へアップデートし、Docker の構成を見直した。",
        "imageUrl": null,
        "createdAt": "2026-02-28T09:10:11.123Z"
      }
    ],
    "page": 1,
    "pageSize": 5,
    "totalCount": 12,
    "totalPages": 3
  }
  ```

#### 9.4 GET /api/diaries/{id}（日記詳細）

- **概要**: 指定した ID の日記詳細を取得。
- **リクエスト**
  - メソッド: `GET`
  - パス: `/api/diaries/{id}`
  - 例: `/api/diaries/f9e2a8b0-4b3c-4c89-8ad5-0e3d1f7a1234`
- **成功レスポンス (200 OK)**
  ```json
  {
    "id": "f9e2a8b0-4b3c-4c89-8ad5-0e3d1f7a1234",
    "title": "今日は.NETを触った",
    "body": "ASP.NET Core と S3 連携を試した。Docker で全部動かせるようにした。",
    "imageUrl": "https://my-diary-images-xxxx.s3.amazonaws.com/diaries/2026/03/01/f9e2a8b0-.../main.jpg",
    "createdAt": "2026-03-01T12:34:56.789Z"
  }
  ```
- **存在しない場合 (404 Not Found)**
  ```json
  {
    "message": "指定された日記は存在しません。",
    "code": "NOT_FOUND"
  }
  ```

#### 9.5 PUT /api/diaries/{id}（日記更新）

- **概要**: 指定 ID の日記のタイトル・本文・画像を更新。画像は差し替えがある場合のみ送信。
- **リクエスト**
  - メソッド: `PUT`
  - パス: `/api/diaries/{id}`
  - ヘッダ: `Content-Type: multipart/form-data`
  - ボディ (multipart フィールド例):
    - `title`: `タイトルを更新した`
    - `body`: `本文を更新した。画像はそのまま。`
    - `image`: （任意）新しい JPEG/PNG 画像
- **成功レスポンス (200 OK)**
  ```json
  {
    "id": "f9e2a8b0-4b3c-4c89-8ad5-0e3d1f7a1234",
    "title": "タイトルを更新した",
    "body": "本文を更新した。画像はそのまま。",
    "imageUrl": "https://my-diary-images-xxxx.s3.amazonaws.com/diaries/2026/03/01/f9e2a8b0-.../main.jpg",
    "createdAt": "2026-03-01T12:34:56.789Z"
  }
  ```
- **存在しない場合 (404 Not Found)**
  ```json
  {
    "message": "指定された日記は存在しません。",
    "code": "NOT_FOUND"
  }
  ```

#### 9.6 DELETE /api/diaries/{id}（日記削除）

- **概要**: 指定 ID の日記を削除（DB の行 + S3 画像）。
- **リクエスト**
  - メソッド: `DELETE`
  - パス: `/api/diaries/{id}`
- **成功レスポンス (204 No Content)**
  - ボディなし。
- **存在しない場合 (404 Not Found)**
  ```json
  {
    "message": "指定された日記は存在しません。",
    "code": "NOT_FOUND"
  }
  ```


