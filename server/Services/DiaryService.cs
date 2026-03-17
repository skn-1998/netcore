using Server.DTOs;
using Server.Exceptions;
using Server.Models;
using Server.Repositories;

namespace Server.Services;

public sealed class DiaryService(
    IDiaryRepository repository,
    IStorageService  storage) : IDiaryService
{
    private const int MaxImageSizeBytes  = 5 * 1024 * 1024; // 5 MB
    private static readonly string[] AllowedContentTypes = ["image/jpeg", "image/png", "image/webp"];

    // ─────────────────────────────────────────────
    // CREATE
    // ─────────────────────────────────────────────

    public async Task<DiaryDto> CreateAsync(CreateDiaryRequest request, CancellationToken ct = default)
    {
        ValidateImage(request.Image);

        var diaryId = Guid.NewGuid();
        var key     = BuildStorageKey(diaryId, request.Image.FileName);

        await using var stream = request.Image.OpenReadStream();
        var upload = await storage.UploadAsync(stream, request.Image.ContentType, key, ct);

        var diary = new Diary
        {
            Id       = diaryId,
            Title    = request.Title,
            Body     = request.Body,
            ImageUrl = upload.Url,
            ImageKey = upload.Key,
        };

        var saved = await repository.AddAsync(diary, ct);
        return ToDto(saved);
    }

    // ─────────────────────────────────────────────
    // READ
    // ─────────────────────────────────────────────

    public async Task<DiaryListDto> GetListAsync(int page, int pageSize, CancellationToken ct = default)
    {
        var (items, total) = await repository.GetPagedAsync(page, pageSize, ct);
        var totalPages     = (int)Math.Ceiling(total / (double)pageSize);

        return new DiaryListDto(
            Items:      items.Select(ToDto).ToList(),
            Page:       page,
            PageSize:   pageSize,
            TotalCount: total,
            TotalPages: totalPages
        );
    }

    public async Task<DiaryDto> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var diary = await repository.GetByIdAsync(id, ct)
            ?? throw new NotFoundException(id);
        return ToDto(diary);
    }

    // ─────────────────────────────────────────────
    // UPDATE
    // ─────────────────────────────────────────────

    public async Task<DiaryDto> UpdateAsync(Guid id, UpdateDiaryRequest request, CancellationToken ct = default)
    {
        var diary = await repository.GetByIdAsync(id, ct)
            ?? throw new NotFoundException(id);

        diary.Title = request.Title;
        diary.Body  = request.Body;

        if (request.Image is not null)
        {
            ValidateImage(request.Image);

            // 旧画像を S3 から削除し、新画像をアップロード
            await storage.DeleteAsync(diary.ImageKey, ct);

            var newKey = BuildStorageKey(id, request.Image.FileName);
            await using var stream = request.Image.OpenReadStream();
            var upload = await storage.UploadAsync(stream, request.Image.ContentType, newKey, ct);

            diary.ImageUrl = upload.Url;
            diary.ImageKey = upload.Key;
        }

        var updated = await repository.UpdateAsync(diary, ct);
        return ToDto(updated);
    }

    // ─────────────────────────────────────────────
    // DELETE
    // ─────────────────────────────────────────────

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var diary = await repository.GetByIdAsync(id, ct)
            ?? throw new NotFoundException(id);

        await storage.DeleteAsync(diary.ImageKey, ct);
        await repository.DeleteAsync(diary, ct);
    }

    // ─────────────────────────────────────────────
    // Private helpers
    // ─────────────────────────────────────────────

    private static void ValidateImage(IFormFile image)
    {
        if (image.Length == 0)
            throw new ValidationException("image", "画像ファイルは必須です。");

        if (image.Length > MaxImageSizeBytes)
            throw new ValidationException("image", "画像は 5MB 以内にしてください。");

        if (!AllowedContentTypes.Contains(image.ContentType))
            throw new ValidationException("image", "jpeg / png / webp のみ許可しています。");
    }

    private static string BuildStorageKey(Guid diaryId, string fileName)
    {
        var ext  = Path.GetExtension(fileName).ToLowerInvariant();
        var now  = DateTimeOffset.UtcNow;
        return $"diaries/{now:yyyy}/{now:MM}/{now:dd}/{diaryId}/{Guid.NewGuid()}{ext}";
    }

    private static DiaryDto ToDto(Diary d) =>
        new(d.Id, d.Title, d.Body, d.ImageUrl, d.CreatedAt);
}
