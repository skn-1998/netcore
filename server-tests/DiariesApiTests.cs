using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Server.Data;
using Xunit;

namespace Server.Tests;

/// <summary>
/// E2E API 統合テスト。
/// InMemory DB + FakeStorageService を使用し、実際の HTTP リクエスト/レスポンスを検証する。
/// </summary>
public class DiariesApiTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient                _client;
    private readonly CustomWebApplicationFactory _factory;

    public DiariesApiTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client  = factory.CreateClient();
    }

    // ─────────────────────────────────────────────
    // POST /api/diaries
    // ─────────────────────────────────────────────

    [Fact(DisplayName = "POST 正常系: 201 + レスポンス DTO が返り、DB に保存される")]
    public async Task Post_ReturnsCreated_And_PersistsToDb()
    {
        var response = await _client.PostAsync("/api/diaries", BuildForm("テストタイトル", "テスト本文"));

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var json = await response.Content.ReadFromJsonAsync<DiaryResponse>();
        json.Should().NotBeNull();
        json!.Id.Should().NotBe(Guid.Empty);
        json.Title.Should().Be("テストタイトル");
        json.Body.Should().Be("テスト本文");
        json.ImageUrl.Should().StartWith("https://fake-s3.example.com/");

        // DB に保存されていること
        using var scope = _factory.Services.CreateScope();
        var db    = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var saved = await db.Diaries.FindAsync(json.Id);
        saved.Should().NotBeNull();
        saved!.Title.Should().Be("テストタイトル");

        // S3 に 1 回アップロードされたこと
        _factory.FakeStorage.UploadedKeys.Should().HaveCount(1);
    }

    [Fact(DisplayName = "POST 異常系: タイトル空で 400 + VALIDATION_ERROR")]
    public async Task Post_ReturnsBadRequest_WhenTitleIsEmpty()
    {
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(string.Empty), "title");
        form.Add(new StringContent("本文だけ"), "body");
        form.Add(MakeImageContent(), "image", "test.jpg");

        var response = await _client.PostAsync("/api/diaries", form);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var body = await response.Content.ReadAsStringAsync();
        body.Should().Contain("VALIDATION_ERROR");
    }

    [Fact(DisplayName = "POST 異常系: 画像なしで 400")]
    public async Task Post_ReturnsBadRequest_WhenImageIsMissing()
    {
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent("タイトル"), "title");
        form.Add(new StringContent("本文"), "body");
        // image フィールドなし

        var response = await _client.PostAsync("/api/diaries", form);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // ─────────────────────────────────────────────
    // GET /api/diaries
    // ─────────────────────────────────────────────

    [Fact(DisplayName = "GET 一覧 正常系: 0 件でも 200 + 空配列")]
    public async Task GetList_ReturnsOk_WithEmptyItems_WhenNoDiaries()
    {
        // 別 factory（DB が空）を使う
        await using var emptyFactory = new CustomWebApplicationFactory();
        var client = emptyFactory.CreateClient();

        var response = await client.GetAsync("/api/diaries?page=1&pageSize=5");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await response.Content.ReadFromJsonAsync<DiaryListResponse>();
        json.Should().NotBeNull();
        json!.Items.Should().BeEmpty();
        json.TotalCount.Should().Be(0);
    }

    [Fact(DisplayName = "GET 一覧 正常系: 作成した日記が一覧に含まれる")]
    public async Task GetList_ReturnsCreatedDiary()
    {
        await using var factory = new CustomWebApplicationFactory();
        var client = factory.CreateClient();

        await client.PostAsync("/api/diaries", BuildForm("一覧テスト", "本文"));

        var response = await client.GetAsync("/api/diaries");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await response.Content.ReadFromJsonAsync<DiaryListResponse>();
        json!.TotalCount.Should().Be(1);
        json.Items[0].Title.Should().Be("一覧テスト");
    }

    // ─────────────────────────────────────────────
    // GET /api/diaries/{id}
    // ─────────────────────────────────────────────

    [Fact(DisplayName = "GET 詳細 正常系: 存在する ID で 200")]
    public async Task GetById_ReturnsOk_WhenDiaryExists()
    {
        await using var factory = new CustomWebApplicationFactory();
        var client  = factory.CreateClient();
        var created = await CreateDiaryAsync(client, "詳細テスト", "本文");

        var response = await client.GetAsync($"/api/diaries/{created.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await response.Content.ReadFromJsonAsync<DiaryResponse>();
        json!.Title.Should().Be("詳細テスト");
    }

    [Fact(DisplayName = "GET 詳細 異常系: 存在しない ID で 404 + NOT_FOUND")]
    public async Task GetById_ReturnsNotFound_WhenIdDoesNotExist()
    {
        var response = await _client.GetAsync($"/api/diaries/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var body = await response.Content.ReadAsStringAsync();
        body.Should().Contain("NOT_FOUND");
    }

    // ─────────────────────────────────────────────
    // PUT /api/diaries/{id}
    // ─────────────────────────────────────────────

    [Fact(DisplayName = "PUT 正常系: タイトル・本文が更新され、DB に反映される")]
    public async Task Put_UpdatesTitleAndBody_AndPersistsToDb()
    {
        await using var factory = new CustomWebApplicationFactory();
        var client  = factory.CreateClient();
        var created = await CreateDiaryAsync(client, "元タイトル", "元本文");

        using var form = new MultipartFormDataContent();
        form.Add(new StringContent("更新後タイトル"), "title");
        form.Add(new StringContent("更新後本文"), "body");

        var response = await client.PutAsync($"/api/diaries/{created.Id}", form);
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await response.Content.ReadFromJsonAsync<DiaryResponse>();
        json!.Title.Should().Be("更新後タイトル");
        json.Body.Should().Be("更新後本文");
        json.ImageUrl.Should().Be(created.ImageUrl); // 画像は変わらない

        // DB 反映確認
        using var scope = factory.Services.CreateScope();
        var db    = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var saved = await db.Diaries.FindAsync(created.Id);
        saved!.Title.Should().Be("更新後タイトル");
    }

    [Fact(DisplayName = "PUT 異常系: 存在しない ID で 404")]
    public async Task Put_ReturnsNotFound_WhenIdDoesNotExist()
    {
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent("更新後タイトル"), "title");
        form.Add(new StringContent("更新後本文"), "body");

        var response = await _client.PutAsync($"/api/diaries/{Guid.NewGuid()}", form);
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // ─────────────────────────────────────────────
    // DELETE /api/diaries/{id}
    // ─────────────────────────────────────────────

    [Fact(DisplayName = "DELETE 正常系: 204 が返り、DB から削除される")]
    public async Task Delete_ReturnsNoContent_And_RemovesFromDb()
    {
        await using var factory = new CustomWebApplicationFactory();
        var client  = factory.CreateClient();
        var created = await CreateDiaryAsync(client, "削除対象", "本文");

        var deleteResponse = await client.DeleteAsync($"/api/diaries/{created.Id}");
        deleteResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // 削除後は 404
        var getResponse = await client.GetAsync($"/api/diaries/{created.Id}");
        getResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);

        // DB からも消えていること
        using var scope = factory.Services.CreateScope();
        var db    = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var saved = await db.Diaries.FindAsync(created.Id);
        saved.Should().BeNull();

        // S3 の DeleteAsync が呼ばれたこと
        factory.FakeStorage.DeletedKeys.Should().HaveCount(1);
    }

    [Fact(DisplayName = "DELETE 異常系: 存在しない ID で 404")]
    public async Task Delete_ReturnsNotFound_WhenIdDoesNotExist()
    {
        var response = await _client.DeleteAsync($"/api/diaries/{Guid.NewGuid()}");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // ─────────────────────────────────────────────
    // Helpers
    // ─────────────────────────────────────────────

    private static MultipartFormDataContent BuildForm(string title, string body)
    {
        var form = new MultipartFormDataContent();
        form.Add(new StringContent(title), "title");
        form.Add(new StringContent(body), "body");
        form.Add(MakeImageContent(), "image", "test.jpg");
        return form;
    }

    private static ByteArrayContent MakeImageContent()
    {
        var bytes   = new byte[] { 0xFF, 0xD8, 0xFF, 0xD9 }; // JPEG シグネチャ
        var content = new ByteArrayContent(bytes);
        content.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        return content;
    }

    private static async Task<DiaryResponse> CreateDiaryAsync(HttpClient client, string title, string body)
    {
        var response = await client.PostAsync("/api/diaries", BuildForm(title, body));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<DiaryResponse>())!;
    }

    private sealed record DiaryResponse(
        Guid           Id,
        string         Title,
        string         Body,
        string         ImageUrl,
        DateTimeOffset CreatedAt
    );

    private sealed record DiaryListResponse(
        List<DiaryResponse> Items,
        int Page,
        int PageSize,
        int TotalCount,
        int TotalPages
    );
}
