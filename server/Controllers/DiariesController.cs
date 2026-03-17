using Microsoft.AspNetCore.Mvc;
using Server.DTOs;
using Server.Exceptions;
using Server.Services;

namespace Server.Controllers;

[ApiController]
[Route("api/diaries")]
public sealed class DiariesController(IDiaryService service) : ControllerBase
{
    // ─────────────────────────────────────────────
    // POST /api/diaries
    // ─────────────────────────────────────────────

    [HttpPost]
    public async Task<IActionResult> Create([FromForm] CreateDiaryRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
            return BadRequest(ErrorResponse.Validation("title", "タイトルは必須です。"));

        if (string.IsNullOrWhiteSpace(request.Body))
            return BadRequest(ErrorResponse.Validation("body", "本文は必須です。"));

        if (request.Image is null)
            return BadRequest(ErrorResponse.Validation("image", "画像ファイルは必須です。"));

        try
        {
            var dto = await service.CreateAsync(request, ct);
            return CreatedAtAction(nameof(GetById), new { id = dto.Id }, dto);
        }
        catch (ValidationException ex)
        {
            return BadRequest(ErrorResponse.Validation(ex.Field, ex.Message));
        }
    }

    // ─────────────────────────────────────────────
    // GET /api/diaries
    // ─────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> GetList(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default)
    {
        if (page < 1)     page     = 1;
        if (pageSize < 1) pageSize = 10;
        if (pageSize > 50) pageSize = 50;

        var result = await service.GetListAsync(page, pageSize, ct);
        return Ok(result);
    }

    // ─────────────────────────────────────────────
    // GET /api/diaries/{id}
    // ─────────────────────────────────────────────

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        try
        {
            var dto = await service.GetByIdAsync(id, ct);
            return Ok(dto);
        }
        catch (NotFoundException)
        {
            return NotFound(ErrorResponse.NotFound());
        }
    }

    // ─────────────────────────────────────────────
    // PUT /api/diaries/{id}
    // ─────────────────────────────────────────────

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromForm] UpdateDiaryRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
            return BadRequest(ErrorResponse.Validation("title", "タイトルは必須です。"));

        if (string.IsNullOrWhiteSpace(request.Body))
            return BadRequest(ErrorResponse.Validation("body", "本文は必須です。"));

        try
        {
            var dto = await service.UpdateAsync(id, request, ct);
            return Ok(dto);
        }
        catch (NotFoundException)
        {
            return NotFound(ErrorResponse.NotFound());
        }
        catch (ValidationException ex)
        {
            return BadRequest(ErrorResponse.Validation(ex.Field, ex.Message));
        }
    }

    // ─────────────────────────────────────────────
    // DELETE /api/diaries/{id}
    // ─────────────────────────────────────────────

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        try
        {
            await service.DeleteAsync(id, ct);
            return NoContent();
        }
        catch (NotFoundException)
        {
            return NotFound(ErrorResponse.NotFound());
        }
    }
}

// ─────────────────────────────────────────────
// 共通エラーレスポンス形式
// ─────────────────────────────────────────────

file static class ErrorResponse
{
    public static object Validation(string field, string message) => new
    {
        message = "入力に誤りがあります。",
        code    = "VALIDATION_ERROR",
        details = new Dictionary<string, string[]>
        {
            [field] = [message]
        }
    };

    public static object NotFound() => new
    {
        message = "指定された日記は存在しません。",
        code    = "NOT_FOUND"
    };
}
