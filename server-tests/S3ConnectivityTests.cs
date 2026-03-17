using Amazon;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using FluentAssertions;
using Xunit;
using Xunit.Abstractions;

namespace Server.Tests;

/// <summary>
/// S3 疎通テスト。
/// 実行前に .env の内容を環境変数にセットするか、
///   $env:AWS_ACCESS_KEY_ID="..."
///   $env:AWS_SECRET_ACCESS_KEY="..."
///   $env:AWS_REGION="ap-northeast-1"
///   $env:DIARY_S3_BUCKET_NAME="..."
/// を PowerShell で実行してください。
///
/// 通常のテスト実行からは除外されます:
///   dotnet test --filter "Category=S3"
/// </summary>
[Trait("Category", "S3")]
public sealed class S3ConnectivityTests(ITestOutputHelper output)
{
    private const string EnvFile = @"..\.env";   // server-tests から見た相対パス

    // ─────────────────────────────────────────────
    // 1. バケット到達確認
    // ─────────────────────────────────────────────

    [Fact(DisplayName = "S3: 認証情報とエンドポイント設定が正しい (Presigned URL 生成)")]
    public void PresignedUrlGeneration_SucceedsWithConfiguredCredentials()
    {
        var (client, bucket) = CreateClientFromEnv();
        var region           = GetEnvOrDefault("AWS_REGION", "ap-northeast-1");

        // GetPreSignedURL は AWS への通信を行わずローカルで署名を生成する
        var url = client.GetPreSignedURL(new GetPreSignedUrlRequest
        {
            BucketName = bucket,
            Key        = "tests/presign-check.txt",
            Expires    = DateTime.UtcNow.AddMinutes(1),
            Verb       = HttpVerb.GET,
        });

        output.WriteLine($"Presigned URL prefix: {url[..80]}...");

        url.Should().StartWith("https://");
        url.Should().Contain(bucket);
        url.Should().Contain(region);
        url.Should().Contain("X-Amz-Signature=");
    }

    // ─────────────────────────────────────────────
    // 2. Upload → URL 取得 → Delete のラウンドトリップ
    // ─────────────────────────────────────────────

    [Fact(DisplayName = "S3: テスト画像のアップロード・公開 URL 取得・削除")]
    public async Task UploadAndDelete_RoundTrip()
    {
        var (client, bucket) = CreateClientFromEnv();
        var region           = GetEnvOrDefault("AWS_REGION", "ap-northeast-1");
        var key              = $"tests/s3-connectivity-{Guid.NewGuid()}.txt";
        var content          = $"S3 疎通テスト: {DateTimeOffset.UtcNow:O}";

        // ── Upload ──────────────────────────────
        var putRequest = new PutObjectRequest
        {
            BucketName  = bucket,
            Key         = key,
            ContentType = "text/plain; charset=utf-8",
            ContentBody = content,
            // ACL は使わない（バケット側の公開ポリシーに委ねる）
        };

        var putResponse = await client.PutObjectAsync(putRequest);
        output.WriteLine($"PUT key={key} => {(int)putResponse.HttpStatusCode}");
        ((int)putResponse.HttpStatusCode).Should().BeInRange(200, 204);

        // ── Presigned URL で疎通確認 ────────────
        var presignRequest = new GetPreSignedUrlRequest
        {
            BucketName = bucket,
            Key        = key,
            Expires    = DateTime.UtcNow.AddMinutes(5),
            Verb       = HttpVerb.GET,
        };
        var presignedUrl = client.GetPreSignedURL(presignRequest);
        output.WriteLine($"Presigned URL: {presignedUrl[..80]}...");

        using var http     = new HttpClient();
        var       httpResp = await http.GetAsync(presignedUrl);
        output.WriteLine($"HTTP GET => {(int)httpResp.StatusCode}");
        httpResp.IsSuccessStatusCode.Should().BeTrue(
            because: "プリサインド URL でオブジェクトにアクセスできるはずです");

        var body = await httpResp.Content.ReadAsStringAsync();
        body.Should().Be(content);

        // ── Delete ──────────────────────────────
        var delResponse = await client.DeleteObjectAsync(bucket, key);
        output.WriteLine($"DELETE key={key} => {(int)delResponse.HttpStatusCode}");
        ((int)delResponse.HttpStatusCode).Should().BeInRange(200, 204);

        // 削除後にプリサインド URL は 403 or 404
        var afterDel = await http.GetAsync(presignedUrl);
        output.WriteLine($"After delete GET => {(int)afterDel.StatusCode}");
        afterDel.IsSuccessStatusCode.Should().BeFalse(
            because: "削除後はアクセス不可のはずです");
    }

    // ─────────────────────────────────────────────
    // Helpers
    // ─────────────────────────────────────────────

    private (AmazonS3Client client, string bucket) CreateClientFromEnv()
    {
        LoadDotEnv();

        var accessKey = GetEnvRequired("AWS_ACCESS_KEY_ID");
        var secretKey = GetEnvRequired("AWS_SECRET_ACCESS_KEY");
        var region    = GetEnvOrDefault("AWS_REGION", "ap-northeast-1");
        var bucket    = GetEnvRequired("DIARY_S3_BUCKET_NAME");

        output.WriteLine($"Region: {region}, Bucket: {bucket}");

        var credentials = new BasicAWSCredentials(accessKey, secretKey);
        var endpoint    = RegionEndpoint.GetBySystemName(region);
        var client      = new AmazonS3Client(credentials, endpoint);

        return (client, bucket);
    }

    /// <summary>
    /// .env ファイルが存在すれば読み込み、環境変数に展開する。
    /// CI やコンテナ環境では既に環境変数がセットされているため、上書きしない。
    /// </summary>
    private static void LoadDotEnv()
    {
        var dir  = AppContext.BaseDirectory;
        string? envPath = null;

        // 実行ディレクトリから上位にさかのぼって .env を探す
        for (var d = new DirectoryInfo(dir); d is not null; d = d.Parent)
        {
            var candidate = Path.Combine(d.FullName, ".env");
            if (File.Exists(candidate)) { envPath = candidate; break; }
        }

        if (envPath is null) return;

        foreach (var line in File.ReadAllLines(envPath))
        {
            var trimmed = line.Trim();
            if (trimmed.StartsWith('#') || !trimmed.Contains('=')) continue;

            var idx   = trimmed.IndexOf('=');
            var name  = trimmed[..idx].Trim();
            var value = trimmed[(idx + 1)..].Trim();

            // 既にセットされている場合は上書きしない
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(name)))
                Environment.SetEnvironmentVariable(name, value);
        }
    }

    private static string GetEnvRequired(string name) =>
        Environment.GetEnvironmentVariable(name)
        ?? throw new InvalidOperationException(
            $"環境変数 '{name}' が設定されていません。" +
            $".env ファイルを確認するか PowerShell で $env:{name}=\"...\" を実行してください。");

    private static string GetEnvOrDefault(string name, string defaultValue) =>
        Environment.GetEnvironmentVariable(name) ?? defaultValue;
}
