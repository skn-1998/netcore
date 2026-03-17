using Microsoft.EntityFrameworkCore;
using Server.Data;
using Server.Models;

namespace Server.Repositories;

public sealed class EfDiaryRepository(AppDbContext db) : IDiaryRepository
{
    public Task<Diary?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => db.Diaries.FindAsync([id], ct).AsTask();

    public async Task<(IReadOnlyList<Diary> Items, int TotalCount)> GetPagedAsync(
        int page, int pageSize, CancellationToken ct = default)
    {
        var query      = db.Diaries.OrderByDescending(d => d.CreatedAt);
        var totalCount = await query.CountAsync(ct);
        var items      = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, totalCount);
    }

    public async Task<Diary> AddAsync(Diary diary, CancellationToken ct = default)
    {
        db.Diaries.Add(diary);
        await db.SaveChangesAsync(ct);
        return diary;
    }

    public async Task<Diary> UpdateAsync(Diary diary, CancellationToken ct = default)
    {
        await db.SaveChangesAsync(ct);
        return diary;
    }

    public async Task DeleteAsync(Diary diary, CancellationToken ct = default)
    {
        db.Diaries.Remove(diary);
        await db.SaveChangesAsync(ct);
    }
}
