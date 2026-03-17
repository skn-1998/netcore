using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Server.Data;
using Server.Services;
using Server.Tests.Fakes;

namespace Server.Tests;

/// <summary>
/// API 統合テスト用の WebApplicationFactory。
/// - PostgreSQL → InMemory DB に差し替え（テスト間 DB 分離）
/// - S3StorageService → FakeStorageService に差し替え（AWS を呼ばない）
/// </summary>
public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    public string DbName { get; } = "TestDb_" + Guid.NewGuid();

    /// <summary>テストから S3 呼び出しを検証できるよう公開する。</summary>
    public FakeStorageService FakeStorage { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // PostgreSQL → InMemory DB
            var dbDescriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
            if (dbDescriptor is not null)
                services.Remove(dbDescriptor);

            services.AddDbContext<AppDbContext>(options =>
                options.UseInMemoryDatabase(DbName));

            // S3StorageService → FakeStorageService
            var s3Descriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(IStorageService));
            if (s3Descriptor is not null)
                services.Remove(s3Descriptor);

            services.AddSingleton<IStorageService>(FakeStorage);
        });
    }
}
