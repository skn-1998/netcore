using Server.DTOs;

namespace Server.Services;

public interface IDiaryService
{
    Task<DiaryDto>      CreateAsync(CreateDiaryRequest request, CancellationToken ct = default);
    Task<DiaryListDto>  GetListAsync(int page, int pageSize, CancellationToken ct = default);
    Task<DiaryDto>      GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<DiaryDto>      UpdateAsync(Guid id, UpdateDiaryRequest request, CancellationToken ct = default);
    Task                DeleteAsync(Guid id, CancellationToken ct = default);
}
