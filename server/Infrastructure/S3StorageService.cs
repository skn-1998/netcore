using Amazon;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Options;
using Server.Services;

namespace Server.Infrastructure;

public sealed class S3StorageService : IStorageService, IAsyncDisposable
{
    private readonly IAmazonS3  _s3;
    private readonly S3Options  _options;
    private readonly string     _publicUrlBase;

    public S3StorageService(IOptions<S3Options> options, IConfiguration config)
    {
        _options = options.Value;

        // 認証情報は環境変数 AWS_ACCESS_KEY_ID / AWS_SECRET_ACCESS_KEY から自動取得。
        // ローカル開発では .env → docker-compose 経由で注入される。
        var accessKey  = config["AWS_ACCESS_KEY_ID"]     ?? Environment.GetEnvironmentVariable("AWS_ACCESS_KEY_ID")     ?? "";
        var secretKey  = config["AWS_SECRET_ACCESS_KEY"] ?? Environment.GetEnvironmentVariable("AWS_SECRET_ACCESS_KEY") ?? "";

        var credentials = new BasicAWSCredentials(accessKey, secretKey);
        var region      = RegionEndpoint.GetBySystemName(_options.Region);
        _s3 = new AmazonS3Client(credentials, region);

        _publicUrlBase = _options.PublicUrlBase
            ?? $"https://{_options.BucketName}.s3.{_options.Region}.amazonaws.com";
    }

    public async Task<StorageUploadResult> UploadAsync(
        Stream stream, string contentType, string key, CancellationToken ct = default)
    {
        var request = new PutObjectRequest
        {
            BucketName  = _options.BucketName,
            Key         = key,
            InputStream = stream,
            ContentType = contentType,
            // ACL は使わない（バケット側の公開ポリシーに委ねる）
        };

        await _s3.PutObjectAsync(request, ct);

        var url = $"{_publicUrlBase}/{key}";
        return new StorageUploadResult(url, key);
    }

    public async Task DeleteAsync(string key, CancellationToken ct = default)
    {
        var request = new DeleteObjectRequest
        {
            BucketName = _options.BucketName,
            Key        = key,
        };

        await _s3.DeleteObjectAsync(request, ct);
    }

    public async ValueTask DisposeAsync()
    {
        _s3.Dispose();
        await ValueTask.CompletedTask;
    }
}
