using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace FCG.Api.Tests.Api;

public sealed class ApiEndpointsTests(FcgApiFactory factory) : IClassFixture<FcgApiFactory>
{
    [Fact]
    public async Task RegisterRejectsWeakPasswordAndInvalidEmail()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/register",
            new { name = "Fraco", email = "email-invalido", password = "12345678" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var errors = body.GetProperty("errors");
        Assert.True(errors.TryGetProperty("password", out _));
        Assert.True(errors.TryGetProperty("email", out _) || errors.TryGetProperty("Email", out _));
    }

    [Fact]
    public async Task RegisterRejectsDuplicateEmailIgnoringCase()
    {
        var client = factory.CreateClient();
        var email = $"dup-{Guid.NewGuid():N}@fcg.test";

        var first = await client.PostAsJsonAsync("/api/auth/register", new { name = "Primeiro", email, password = "Senha123!" });
        var second = await client.PostAsJsonAsync("/api/auth/register",
            new { name = "Segundo", email = email.ToUpperInvariant(), password = "Senha123!" });

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task LoginWithWrongPasswordReturnsUnauthorized()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/auth/login",
            new { email = FcgApiFactory.AdminEmail, password = "Errada123!" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task LibraryRequiresToken()
    {
        var response = await factory.CreateClient().GetAsync("/api/library");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task RegularUserCannotUseAdministrativeEndpoints()
    {
        var user = await factory.CreateUserClientAsync();

        var createGame = await user.PostAsJsonAsync("/api/games", new { title = "Hack", description = "Sem permissão", price = 1 });
        var listUsers = await user.GetAsync("/api/users");

        Assert.Equal(HttpStatusCode.Forbidden, createGame.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, listUsers.StatusCode);
    }

    [Fact]
    public async Task AdminCreatesGameAndPromotionAndCatalogShowsDiscount()
    {
        var admin = await factory.CreateAdminClientAsync();
        var game = await CreateGameAsync(admin, 100m);

        var promotion = await admin.PostAsJsonAsync("/api/promotions", new
        {
            name = "Lançamento",
            description = "Desconto de estreia",
            discountPercent = 35m,
            startsAt = DateTime.UtcNow.AddMinutes(-5),
            endsAt = DateTime.UtcNow.AddDays(1),
            gameId = game.GetProperty("id").GetGuid()
        });
        Assert.Equal(HttpStatusCode.Created, promotion.StatusCode);

        var catalog = await factory.CreateClient().GetFromJsonAsync<JsonElement>("/api/games");
        var listed = catalog.EnumerateArray().Single(item => item.GetProperty("id").GetGuid() == game.GetProperty("id").GetGuid());
        Assert.True(listed.GetProperty("discountPercent").GetDecimal() >= 35m);
    }

    [Fact]
    public async Task InvalidPromotionIsRejectedByDomainRule()
    {
        var admin = await factory.CreateAdminClientAsync();

        var response = await admin.PostAsJsonAsync("/api/promotions", new
        {
            name = "Datas invertidas",
            description = "Termina antes de começar",
            discountPercent = 10m,
            startsAt = DateTime.UtcNow.AddDays(2),
            endsAt = DateTime.UtcNow.AddDays(1),
            gameId = (Guid?)null
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(body.GetProperty("errors").TryGetProperty("endsAt", out _));
        Assert.True(body.TryGetProperty("traceId", out _));
    }

    [Fact]
    public async Task UserAcquiresGameOnceAndSeesItInLibrary()
    {
        var admin = await factory.CreateAdminClientAsync();
        var game = await CreateGameAsync(admin, 30m);
        var gameId = game.GetProperty("id").GetGuid();
        var user = await factory.CreateUserClientAsync();

        var first = await user.PostAsync($"/api/library/{gameId}/acquire", null);
        var second = await user.PostAsync($"/api/library/{gameId}/acquire", null);
        var library = await user.GetFromJsonAsync<JsonElement>("/api/library");

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Contains(library.EnumerateArray(), item => item.GetProperty("id").GetGuid() == gameId);
    }

    [Fact]
    public async Task AdminCannotDeactivateOwnAccount()
    {
        var admin = await factory.CreateAdminClientAsync();
        var users = await admin.GetFromJsonAsync<JsonElement>("/api/users");
        var adminId = users.EnumerateArray()
            .Single(item => item.GetProperty("email").GetString() == FcgApiFactory.AdminEmail)
            .GetProperty("id").GetGuid();

        var response = await admin.PatchAsJsonAsync($"/api/users/{adminId}/status", new { isActive = false });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task ResponsesCarryCorrelationId()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Correlation-ID", "demo-correlation-123");

        var response = await client.GetAsync("/");

        Assert.Equal("demo-correlation-123", response.Headers.GetValues("X-Correlation-ID").Single());
    }

    private static async Task<JsonElement> CreateGameAsync(HttpClient admin, decimal price)
    {
        var response = await admin.PostAsJsonAsync("/api/games", new
        {
            title = $"Jogo {Guid.NewGuid():N}"[..20],
            description = "Jogo criado pelo teste de integração",
            price
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }
}
