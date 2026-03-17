namespace Server.DTOs;

/// <summary>
/// 日記の読み取り用 DTO（一覧・詳細・作成・更新レスポンス共通）
/// </summary>
public sealed record DiaryDto(
    Guid            Id,
    string          Title,
    string          Body,
    string          ImageUrl,
    DateTimeOffset  CreatedAt
);

/// <summary>
/// GET /api/diaries の一覧レスポンス
/// </summary>
public sealed record DiaryListDto(
    IReadOnlyList<DiaryDto> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages
);

/// <summary>
/// POST /api/diaries のリクエスト
/// </summary>
public sealed record CreateDiaryRequest(
    string      Title,
    string      Body,
    IFormFile   Image
);

/// <summary>
/// PUT /api/diaries/{id} のリクエスト
/// </summary>
public sealed record UpdateDiaryRequest(
    string      Title,
    string      Body,
    IFormFile?  Image   // null の場合は既存画像を維持
);
