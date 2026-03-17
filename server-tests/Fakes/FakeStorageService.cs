using Server.Services;

namespace Server.Tests.Fakes;

/// <summary>
/// テスト用ストレージサービス。実際の S3 を呼ばず、インメモリで Upload/Delete を記録する。
/// </summary>
public sealed class FakeStorageService : IStorageService
{
    private readonly List<string> _uploadedKeys = [];
    private readonly List<string> _deletedKeys  = [];

    public IReadOnlyList<string> UploadedKeys => _uploadedKeys;
    public IReadOnlyList<string> DeletedKeys  => _deletedKeys;

    public Task<StorageUploadResult> UploadAsync(
        Stream stream, string contentType, string key, CancellationToken ct = default)
    {
        _uploadedKeys.Add(key);
        var url = $"https://fake-s3.example.com/{key}";
        return Task.FromResult(new StorageUploadResult(url, key));
    }

    public Task DeleteAsync(string key, CancellationToken ct = default)
    {
        _deletedKeys.Add(key);
        return Task.CompletedTask;
    }
}
