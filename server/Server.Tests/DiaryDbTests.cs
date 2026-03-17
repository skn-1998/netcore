using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Server.Data;
using Server.Models;
using Xunit;

namespace Server.Tests;

/// <summary>
/// AppDbContext を InMemory DB で直接操作する CRUD テスト。
/// コントローラー・HTTP を介さず、DB 層単体の動作を検証する。
/// </summary>
public class DiaryDbTests
{
    private static AppDbContext CreateContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        return new AppDbContext(options);
    }

    // ─────────────────────────────────────────────
    // INSERT
    // ─────────────────────────────────────────────

    [Fact(DisplayName = "INSERT: Diary を保存すると DB に 1 件追加される")]
    public async Task Insert_SavesDiaryToDb()
    {
        await using var ctx = CreateContext(nameof(Insert_SavesDiaryToDb));

        var diary = new Diary
        {
            Title    = "テスト日記",
            Body     = "本文です",
            ImageUrl = "https://example.com/img.jpg",
            ImageKey = "diaries/2026/03/17/test/img.jpg",
        };

        ctx.Diaries.Add(diary);
        await ctx.SaveChangesAsync();

        var saved = await ctx.Diaries.FindAsync(diary.Id);
        saved.Should().NotBeNull();
        saved!.Title.Should().Be("テスト日記");
        saved.Body.Should().Be("本文です");
        saved.ImageUrl.Should().Be("https://example.com/img.jpg");
        saved.ImageKey.Should().Be("diaries/2026/03/17/test/img.jpg");
        saved.CreatedAt.Should().NotBe(default);
    }

    [Fact(DisplayName = "INSERT: Id は Guid.Empty ではない")]
    public async Task Insert_AssignsNonEmptyId()
    {
        await using var ctx = CreateContext(nameof(Insert_AssignsNonEmptyId));

        var diary = new Diary
        {
            Title    = "ID チェック",
            Body     = "本文",
            ImageUrl = "https://example.com/img.jpg",
            ImageKey = "diaries/key.jpg",
        };

        ctx.Diaries.Add(diary);
        await ctx.SaveChangesAsync();

        diary.Id.Should().NotBe(Guid.Empty);
    }

    // ─────────────────────────────────────────────
    // UPDATE
    // ─────────────────────────────────────────────

    [Fact(DisplayName = "UPDATE: Title と Body を変更すると DB に反映される")]
    public async Task Update_ChangesTitleAndBody()
    {
        var dbName = nameof(Update_ChangesTitleAndBody);
        Guid id;

        // Arrange: 別コンテキストで保存（書き込みと読み込みの分離）
        await using (var writeCtx = CreateContext(dbName))
        {
            var diary = new Diary
            {
                Title    = "元タイトル",
                Body     = "元本文",
                ImageUrl = "https://example.com/img.jpg",
                ImageKey = "diaries/key.jpg",
            };
            writeCtx.Diaries.Add(diary);
            await writeCtx.SaveChangesAsync();
            id = diary.Id;
        }

        // Act: 別コンテキストで更新
        await using (var updateCtx = CreateContext(dbName))
        {
            var target = await updateCtx.Diaries.FindAsync(id);
            target.Should().NotBeNull();
            target!.Title = "更新後タイトル";
            target.Body   = "更新後本文";
            await updateCtx.SaveChangesAsync();
        }

        // Assert: さらに別コンテキストで再取得して検証
        await using (var readCtx = CreateContext(dbName))
        {
            var updated = await readCtx.Diaries.FindAsync(id);
            updated.Should().NotBeNull();
            updated!.Title.Should().Be("更新後タイトル");
            updated.Body.Should().Be("更新後本文");
        }
    }

    [Fact(DisplayName = "UPDATE: ImageUrl と ImageKey を差し替えると DB に反映される")]
    public async Task Update_ChangesImageUrlAndKey()
    {
        var dbName = nameof(Update_ChangesImageUrlAndKey);
        Guid id;

        await using (var writeCtx = CreateContext(dbName))
        {
            var diary = new Diary
            {
                Title    = "画像差し替えテスト",
                Body     = "本文",
                ImageUrl = "https://example.com/old.jpg",
                ImageKey = "diaries/old.jpg",
            };
            writeCtx.Diaries.Add(diary);
            await writeCtx.SaveChangesAsync();
            id = diary.Id;
        }

        await using (var updateCtx = CreateContext(dbName))
        {
            var target = await updateCtx.Diaries.FindAsync(id);
            target!.ImageUrl = "https://example.com/new.jpg";
            target.ImageKey  = "diaries/new.jpg";
            await updateCtx.SaveChangesAsync();
        }

        await using (var readCtx = CreateContext(dbName))
        {
            var updated = await readCtx.Diaries.FindAsync(id);
            updated!.ImageUrl.Should().Be("https://example.com/new.jpg");
            updated.ImageKey.Should().Be("diaries/new.jpg");
        }
    }

    // ─────────────────────────────────────────────
    // DELETE
    // ─────────────────────────────────────────────

    [Fact(DisplayName = "DELETE: Diary を削除すると DB から消える")]
    public async Task Delete_RemovesDiaryFromDb()
    {
        var dbName = nameof(Delete_RemovesDiaryFromDb);
        Guid id;

        await using (var writeCtx = CreateContext(dbName))
        {
            var diary = new Diary
            {
                Title    = "削除対象",
                Body     = "本文",
                ImageUrl = "https://example.com/img.jpg",
                ImageKey = "diaries/key.jpg",
            };
            writeCtx.Diaries.Add(diary);
            await writeCtx.SaveChangesAsync();
            id = diary.Id;
        }

        await using (var deleteCtx = CreateContext(dbName))
        {
            var target = await deleteCtx.Diaries.FindAsync(id);
            deleteCtx.Diaries.Remove(target!);
            await deleteCtx.SaveChangesAsync();
        }

        await using (var readCtx = CreateContext(dbName))
        {
            var deleted = await readCtx.Diaries.FindAsync(id);
            deleted.Should().BeNull();
        }
    }

    // ─────────────────────────────────────────────
    // QUERY
    // ─────────────────────────────────────────────

    [Fact(DisplayName = "QUERY: 複数件を createdAt 降順でページング取得できる")]
    public async Task Query_ReturnsDiariesOrderedByCreatedAtDesc()
    {
        var dbName = nameof(Query_ReturnsDiariesOrderedByCreatedAtDesc);

        await using (var writeCtx = CreateContext(dbName))
        {
            for (var i = 1; i <= 5; i++)
            {
                writeCtx.Diaries.Add(new Diary
                {
                    Title     = $"日記 {i}",
                    Body      = $"本文 {i}",
                    ImageUrl  = $"https://example.com/{i}.jpg",
                    ImageKey  = $"diaries/{i}.jpg",
                    CreatedAt = DateTimeOffset.UtcNow.AddMinutes(i),
                });
            }
            await writeCtx.SaveChangesAsync();
        }

        await using (var readCtx = CreateContext(dbName))
        {
            const int page     = 1;
            const int pageSize = 3;

            var items = await readCtx.Diaries
                .OrderByDescending(d => d.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var totalCount = await readCtx.Diaries.CountAsync();

            items.Should().HaveCount(pageSize);
            totalCount.Should().Be(5);
            items[0].Title.Should().Be("日記 5"); // 最新が先頭
        }
    }

    [Fact(DisplayName = "QUERY: 存在しない ID を FindAsync すると null が返る")]
    public async Task Query_ReturnsNull_WhenIdNotFound()
    {
        await using var ctx = CreateContext(nameof(Query_ReturnsNull_WhenIdNotFound));

        var result = await ctx.Diaries.FindAsync(Guid.NewGuid());

        result.Should().BeNull();
    }
}
