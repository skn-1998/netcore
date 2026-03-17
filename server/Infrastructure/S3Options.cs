namespace Server.Infrastructure;

/// <summary>
/// S3 接続設定。appsettings.json の "S3" セクションにバインドされる。
/// </summary>
public sealed class S3Options
{
    public const string SectionName = "S3";

    /// <summary>バケット名（例: net-core-426034303528-ap-northeast-1-an）</summary>
    public required string BucketName { get; init; }

    /// <summary>リージョン（例: ap-northeast-1）</summary>
    public required string Region { get; init; }

    /// <summary>
    /// アップロードした画像の公開 URL プレフィックス。
    /// 例: https://net-core-xxxx.s3.ap-northeast-1.amazonaws.com
    /// null の場合は自動生成する。
    /// </summary>
    public string? PublicUrlBase { get; init; }
}
