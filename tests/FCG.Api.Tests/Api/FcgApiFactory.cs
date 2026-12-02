using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace FCG.Api.Tests.Api;

/// <summary>
/// Sobe a API real em memória com um banco SQLite temporário e um administrador de teste.
/// </summary>
public sealed class FcgApiFactory : WebApplicationFactory<Program>
{
    public const string AdminEmail = "admin@fcg.test";
    public const string AdminPassword = "Admin123!";

    private readonly string _databasePath = Path.Combine(Path.GetTempPath(), $"fcg-tests-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Jwt:Key", "integration-tests-key-with-at-least-32-bytes");
        builder.UseSetting("ConnectionStrings:Default", $"Data Source={_databasePath}");
        builder.UseSetting("Admin:Email", AdminEmail);
        builder.UseSetting("Admin:Password", AdminPassword);
        builder.UseSetting("Logging:Console:FormatterName", "simple");
        builder.UseSetting("Logging:LogLevel:Default", "Warning");
    }

    public async Task<HttpClient> CreateAuthenticatedClientAsync(string email, string password)
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password });
        response.EnsureSuccessStatusCode();
        var login = await response.Content.ReadFromJsonAsync<LoginResult>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.Token);
        return client;
    }

    public Task<HttpClient> CreateAdminClientAsync() => CreateAuthenticatedClientAsync(AdminEmail, AdminPassword);

    public async Task<HttpClient> CreateUserClientAsync()
    {
        var email = $"aluno-{Guid.NewGuid():N}@fcg.test";
        const string password = "Senha123!";
        var anonymous = CreateClient();
        var response = await anonymous.PostAsJsonAsync("/api/auth/register", new { name = "Aluno Teste", email, password });
        response.EnsureSuccessStatusCode();
        return await CreateAuthenticatedClientAsync(email, password);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        SqliteConnection.ClearAllPools();
        foreach (var path in new[] { _databasePath, _databasePath + "-shm", _databasePath + "-wal" })
        {
            try { File.Delete(path); } catch (IOException) { }
        }
    }

    public sealed record LoginResult(string Token, DateTime ExpiresAt);
}
