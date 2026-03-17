using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Server.Data;

namespace Server.Tests;

/// <summary>
/// API 統合テスト用の WebApplicationFactory。
/// PostgreSQL の代わりに InMemory DB を使用し、テスト間の DB を分離する。
/// </summary>
public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    // テストクラスごとに一意な DB 名を使うことでテスト間の干渉を防ぐ
    public string DbName { get; } = "TestDb_" + Guid.NewGuid();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // 本番用 DbContext 登録を削除
            var descriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
            if (descriptor is not null)
                services.Remove(descriptor);

            // InMemory DB に差し替え
            services.AddDbContext<AppDbContext>(options =>
                options.UseInMemoryDatabase(DbName));
        });
    }
}
