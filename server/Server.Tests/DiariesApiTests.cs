using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Xunit;

namespace Server.Tests;

public class DiariesApiTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public DiariesApiTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact(DisplayName = "POST /api/diaries 正常系: 正しい入力で 201 が返る")]
    public async Task PostDiaries_ReturnsCreated_WhenRequestIsValid()
    {
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent("今日は.NETを触った"), "title");
        form.Add(new StringContent("ASP.NET Core と S3 連携を試した。"), "body");

        // ダミー画像バイト列（テスト用）
        var imageBytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xD9 }; // 最小限の JPEG っぽいシグネチャ
        var imageContent = new ByteArrayContent(imageBytes);
        imageContent.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        form.Add(imageContent, "image", "test.jpg");

        var response = await _client.PostAsync("/api/diaries", form);

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var json = await response.Content.ReadFromJsonAsync<DiaryResponse>();
        json.Should().NotBeNull();
        json!.Id.Should().NotBe(Guid.Empty);
        json.Title.Should().Be("今日は.NETを触った");
        json.Body.Should().Be("ASP.NET Core と S3 連携を試した。");
        json.ImageUrl.Should().NotBeNullOrWhiteSpace();
    }

    [Fact(DisplayName = "POST /api/diaries 異常系: タイトル無しで 400 が返る")]
    public async Task PostDiaries_ReturnsBadRequest_WhenTitleIsEmpty()
    {
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(string.Empty), "title");
        form.Add(new StringContent("本文だけ入れたケース"), "body");

        var imageBytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xD9 };
        var imageContent = new ByteArrayContent(imageBytes);
        imageContent.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        form.Add(imageContent, "image", "test.jpg");

        var response = await _client.PostAsync("/api/diaries", form);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "GET /api/diaries 一覧: 200 が返る")]
    public async Task GetDiaries_ReturnsOk()
    {
        var response = await _client.GetAsync("/api/diaries?page=1&pageSize=5");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "GET /api/diaries/{id} 詳細: 存在しない ID で 404 が返る")]
    public async Task GetDiary_ReturnsNotFound_WhenIdDoesNotExist()
    {
        var id = Guid.NewGuid();

        var response = await _client.GetAsync($"/api/diaries/{id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "PUT /api/diaries {id} 正常系: タイトルと本文を更新できる")]
    public async Task PutDiary_UpdatesTitleAndBody()
    {
        // まず 1 件作成
        var created = await CreateDiaryAsync("元のタイトル", "元の本文");

        using var form = new MultipartFormDataContent();
        form.Add(new StringContent("更新後タイトル"), "title");
        form.Add(new StringContent("更新後本文"), "body");
        // 画像は送らないケース（既存の imageUrl を維持）

        var response = await _client.PutAsync($"/api/diaries/{created.Id}", form);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await response.Content.ReadFromJsonAsync<DiaryResponse>();
        json.Should().NotBeNull();
        json!.Id.Should().Be(created.Id);
        json.Title.Should().Be("更新後タイトル");
        json.Body.Should().Be("更新後本文");
        json.ImageUrl.Should().Be(created.ImageUrl);
    }

    [Fact(DisplayName = "DELETE /api/diaries {id} 正常系: 日記を削除できる")]
    public async Task DeleteDiary_RemovesDiary()
    {
        var created = await CreateDiaryAsync("削除対象タイトル", "削除対象本文");

        var deleteResponse = await _client.DeleteAsync($"/api/diaries/{created.Id}");
        deleteResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var getResponse = await _client.GetAsync($"/api/diaries/{created.Id}");
        getResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "PUT /api/diaries {id} 異常系: 存在しない ID で 404")]
    public async Task PutDiary_ReturnsNotFound_WhenIdDoesNotExist()
    {
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent("更新後タイトル"), "title");
        form.Add(new StringContent("更新後本文"), "body");

        var response = await _client.PutAsync($"/api/diaries/{Guid.NewGuid()}", form);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "DELETE /api/diaries {id} 異常系: 存在しない ID で 404")]
    public async Task DeleteDiary_ReturnsNotFound_WhenIdDoesNotExist()
    {
        var response = await _client.DeleteAsync($"/api/diaries/{Guid.NewGuid()}");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // テスト用のレスポンス DTO（AI.md の仕様に対応）
    private sealed record DiaryResponse(
        Guid Id,
        string Title,
        string Body,
        string ImageUrl,
        DateTime CreatedAt
    );

    private async Task<DiaryResponse> CreateDiaryAsync(string title, string body)
    {
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(title), "title");
        form.Add(new StringContent(body), "body");

        var imageBytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xD9 };
        var imageContent = new ByteArrayContent(imageBytes);
        imageContent.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        form.Add(imageContent, "image", "test.jpg");

        var response = await _client.PostAsync("/api/diaries", form);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadFromJsonAsync<DiaryResponse>();
        return json!;
    }
}

