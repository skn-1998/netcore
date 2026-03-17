using Server.Models;

namespace Server.Repositories;

public interface IDiaryRepository
{
    Task<Diary?>                GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<(IReadOnlyList<Diary> Items, int TotalCount)> GetPagedAsync(int page, int pageSize, CancellationToken ct = default);
    Task<Diary>                 AddAsync(Diary diary, CancellationToken ct = default);
    Task<Diary>                 UpdateAsync(Diary diary, CancellationToken ct = default);
    Task                        DeleteAsync(Diary diary, CancellationToken ct = default);
}
