namespace Server.Services;

public interface IStorageService
{
    /// <summary>
    /// ストレージに画像をアップロードし、公開 URL とオブジェクトキーを返す。
    /// </summary>
    /// <param name="stream">画像のバイト列</param>
    /// <param name="contentType">MIME タイプ（例: image/jpeg）</param>
    /// <param name="key">保存先キー（例: diaries/2026/03/17/{id}/main.jpg）</param>
    Task<StorageUploadResult> UploadAsync(
        Stream stream, string contentType, string key, CancellationToken ct = default);

    /// <summary>
    /// 指定キーのオブジェクトをストレージから削除する。
    /// </summary>
    Task DeleteAsync(string key, CancellationToken ct = default);
}

public sealed record StorageUploadResult(
    string Url,  // 公開アクセス URL
    string Key   // ストレージ上のオブジェクトキー
);
