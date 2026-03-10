using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Hosting;

namespace Server.Tests;

/// <summary>
/// API 統合テスト用の WebApplicationFactory。
/// 将来的にテスト専用の設定（DB・S3 モックなど）をここで差し替える。
/// </summary>
public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override IHost CreateHost(IHostBuilder builder)
    {
        // TODO: 必要になったらここでテスト専用のサービス登録を書き換える。
        return base.CreateHost(builder);
    }
}

