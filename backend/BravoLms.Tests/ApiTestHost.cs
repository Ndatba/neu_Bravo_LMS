using System.Net;
using System.Net.Http.Json;
using BravoLms.Api.Data.Seed;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Mvc.Testing.Handlers;

namespace BravoLms.Tests;

/// <summary>Chạy API trong bộ nhớ, dùng CSDL kiểm thử của <see cref="DatabaseFixture"/>.</summary>
public class ApiTestHost : WebApplicationFactory<Program>
{
    /// <summary>Tệp tải lên trong test ghi vào thư mục tạm, không lẫn vào thư mục storage của máy phát triển.</summary>
    public static readonly string StorageRoot = Path.Combine(Path.GetTempPath(), "bravolms-test-storage");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", DatabaseFixture.ConnectionString);
        builder.UseSetting("Database:MigrateOnStartup", "false");
        builder.UseSetting("Security:LoginAttemptsPerMinute", "10000");
        builder.UseSetting("Storage:RootPath", StorageRoot);
    }

    /// <summary>Client có cookie riêng (mỗi client là một "trình duyệt") và tự gửi header X-XSRF-TOKEN.</summary>
    public HttpClient NewBrowser()
    {
        var cookies = new CookieContainer();
        return CreateDefaultClient(new Uri("http://localhost"), new XsrfHandler(cookies), new CookieContainerHandler(cookies));
    }

    public async Task<HttpClient> LoginAsync(string username, string? password = null)
    {
        var client = NewBrowser();
        var res = await client.LoginAsync(username, password ?? DevSeeder.DemoPassword);
        res.EnsureSuccessStatusCode();
        return client;
    }

    private sealed class XsrfHandler(CookieContainer cookies) : DelegatingHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var token = cookies.GetCookies(request.RequestUri!)["XSRF-TOKEN"]?.Value;
            if (token is not null && request.Method != HttpMethod.Get) request.Headers.Add("X-XSRF-TOKEN", token);
            return base.SendAsync(request, ct);
        }
    }
}

public static class ApiClientExtensions
{
    public static async Task<HttpResponseMessage> LoginAsync(this HttpClient client, string username, string password)
    {
        await client.GetAsync("/api/auth/csrf");
        return await client.PostAsJsonAsync("/api/auth/login", new { username, password });
    }
}
