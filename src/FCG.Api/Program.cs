using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;
using FCG.Api.Contracts;
using FCG.Api.Data;
using FCG.Api.Domain;
using FCG.Api.Middleware;
using FCG.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("Defina a variável de ambiente Jwt__Key (mínimo 32 caracteres).");
if (Encoding.UTF8.GetByteCount(jwtKey) < 32)
{
    throw new InvalidOperationException("Jwt__Key deve ter pelo menos 32 bytes.");
}

var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "FCG";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "FCG.Client";
var connectionString = builder.Configuration.GetConnectionString("Default") ?? "Data Source=fcg.db";

builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));
builder.Services.AddSingleton<PasswordHasher<User>>();
builder.Services.AddSingleton(new TokenService(jwtKey, jwtIssuer, jwtAudience));
builder.Services.AddCors(options => options.AddPolicy("Frontend", policy =>
    policy.WithOrigins(builder.Configuration["Frontend:Origin"] ?? "http://localhost:5173")
        .AllowAnyHeader()
        .AllowAnyMethod()
        .WithExposedHeaders(RequestLoggingMiddleware.CorrelationHeader)));
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = true,
            ValidAudience = jwtAudience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ClockSkew = TimeSpan.FromSeconds(30)
        };
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var idText = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!Guid.TryParse(idText, out var userId))
                {
                    context.Fail("Token sem identificador de usuário válido.");
                    return;
                }

                var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(candidate => candidate.Id == userId);
                if (user is null || !user.IsActive ||
                    !context.Principal!.IsInRole(user.Role.ToString()))
                {
                    context.Fail("Conta inativa ou papel alterado. Autentique-se novamente.");
                }
            }
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "FIAP Cloud Games API",
        Version = "v1",
        Description = "MVP da Fase 1: usuários, autenticação JWT, catálogo, biblioteca e promoções."
    });
    options.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "Informe o token JWT obtido em /api/auth/login."
    });
    options.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();

app.UseMiddleware<RequestLoggingMiddleware>();
app.UseMiddleware<ErrorHandlingMiddleware>();
app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();
app.UseSwagger();
app.UseSwaggerUI();

await InitializeDatabaseAsync(app);

app.MapGet("/", () => Results.Ok(new { service = "FCG API", status = "healthy" }))
    .WithTags("Saúde")
    .WithName("Health");

var auth = app.MapGroup("/api/auth").WithTags("Autenticação");

auth.MapPost("/register", async (RegisterRequest request, AppDbContext db, PasswordHasher<User> hasher) =>
{
    var errors = Validate(request);
    if (!EmailPolicy.IsValid(request.Email))
    {
        errors["email"] = ["Informe um e-mail em formato válido."];
    }
    if (!PasswordPolicy.IsValid(request.Password))
    {
        errors["password"] = [PasswordPolicy.Requirement];
    }
    if (errors.Count > 0)
    {
        return Results.ValidationProblem(errors);
    }

    var newUser = new User(request.Name, request.Email, string.Empty);
    if (await db.Users.AnyAsync(user => user.Email == newUser.Email))
    {
        return Results.Conflict(new { message = "Já existe uma conta com este e-mail." });
    }

    newUser.SetPasswordHash(hasher.HashPassword(newUser, request.Password));
    db.Users.Add(newUser);
    try
    {
        await db.SaveChangesAsync();
    }
    catch (DbUpdateException exception) when (IsSqliteUniqueConstraint(exception))
    {
        return Results.Conflict(new { message = "Já existe uma conta com este e-mail." });
    }
    return Results.Created($"/api/users/{newUser.Id}", UserResponse.From(newUser));
}).WithName("RegisterUser");

auth.MapPost("/login", async (LoginRequest request, AppDbContext db, PasswordHasher<User> hasher, TokenService tokens) =>
{
    var errors = Validate(request);
    if (errors.Count > 0)
    {
        return Results.ValidationProblem(errors);
    }

    var email = EmailPolicy.Normalize(request.Email);
    var user = await db.Users.SingleOrDefaultAsync(candidate => candidate.Email == email);
    if (user is null || !user.IsActive ||
        hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
    {
        return Results.Unauthorized();
    }

    var (token, expiresAt) = tokens.Create(user);
    return Results.Ok(new { token, expiresAt, user = UserResponse.From(user) });
}).WithName("Login");

var games = app.MapGroup("/api/games").WithTags("Jogos");

games.MapGet("/", async (AppDbContext db) =>
{
    var now = DateTime.UtcNow;
    var activePromotions = await db.Promotions.AsNoTracking()
        .Where(promotion => promotion.StartsAt <= now && promotion.EndsAt >= now)
        .ToListAsync();
    var catalog = await db.Games.AsNoTracking().OrderBy(game => game.Title).ToListAsync();
    return Results.Ok(catalog.Select(game => GameResponse.From(game, game.BestDiscount(activePromotions, now))));
}).WithName("GetGames");

games.MapPost("/", async (CreateGameRequest request, AppDbContext db) =>
{
    var errors = Validate(request);
    if (errors.Count > 0)
    {
        return Results.ValidationProblem(errors);
    }

    var game = new Game(request.Title, request.Description, request.Price);
    db.Games.Add(game);
    await db.SaveChangesAsync();
    return Results.Created($"/api/games/{game.Id}", GameResponse.From(game));
})
    .RequireAuthorization(policy => policy.RequireRole(nameof(UserRole.Admin)))
    .WithName("CreateGame");

games.MapDelete("/{id:guid}", async (Guid id, AppDbContext db) =>
{
    var game = await db.Games.FindAsync(id);
    if (game is null)
    {
        return Results.NotFound();
    }
    if (await db.UserGames.AnyAsync(ownership => ownership.GameId == id))
    {
        return Results.Conflict(new { message = "O jogo já adquirido não pode ser removido do catálogo." });
    }

    db.Games.Remove(game);
    await db.SaveChangesAsync();
    return Results.NoContent();
})
    .RequireAuthorization(policy => policy.RequireRole(nameof(UserRole.Admin)))
    .WithName("DeleteGame");

var library = app.MapGroup("/api/library").WithTags("Biblioteca").RequireAuthorization();

library.MapGet("/", async (ClaimsPrincipal principal, AppDbContext db) =>
{
    if (!TryGetUserId(principal, out var userId))
    {
        return Results.Unauthorized();
    }

    var ownedGames = await db.UserGames.AsNoTracking()
        .Where(ownership => ownership.UserId == userId)
        .Include(ownership => ownership.Game)
        .OrderByDescending(ownership => ownership.AcquiredAt)
        .Select(ownership => new
        {
            ownership.Game.Id,
            ownership.Game.Title,
            ownership.Game.Description,
            ownership.Game.Price,
            ownership.AcquiredAt
        })
        .ToListAsync();
    return Results.Ok(ownedGames);
}).WithName("GetLibrary");

library.MapPost("/{gameId:guid}/acquire", async (Guid gameId, ClaimsPrincipal principal, AppDbContext db) =>
{
    if (!TryGetUserId(principal, out var userId))
    {
        return Results.Unauthorized();
    }
    if (!await db.Games.AnyAsync(game => game.Id == gameId))
    {
        return Results.NotFound(new { message = "Jogo não encontrado." });
    }

    var ownedGameIds = await db.UserGames
        .Where(ownership => ownership.UserId == userId)
        .Select(ownership => ownership.GameId)
        .ToListAsync();
    UserGame acquisition;
    try
    {
        acquisition = UserGame.Acquire(userId, gameId, ownedGameIds);
    }
    catch (DomainException exception)
    {
        return Results.Conflict(new { message = exception.Message });
    }

    db.UserGames.Add(acquisition);
    try
    {
        await db.SaveChangesAsync();
    }
    catch (DbUpdateException exception) when (IsSqliteUniqueConstraint(exception))
    {
        return Results.Conflict(new { message = "Este jogo já está na sua biblioteca." });
    }

    return Results.Created("/api/library", new { gameId, acquisition.AcquiredAt });
}).WithName("AcquireGame");

var users = app.MapGroup("/api/users").WithTags("Usuários")
    .RequireAuthorization(policy => policy.RequireRole(nameof(UserRole.Admin)));

users.MapGet("/", async (AppDbContext db) =>
{
    var allUsers = await db.Users.AsNoTracking().OrderBy(user => user.Name).ToListAsync();
    return Results.Ok(allUsers.Select(UserResponse.From));
}).WithName("GetUsers");

users.MapPatch("/{id:guid}/role", async (Guid id, ChangeRoleRequest request, ClaimsPrincipal principal, AppDbContext db) =>
{
    if (!Enum.IsDefined(request.Role))
    {
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            ["role"] = ["O papel informado não é válido."]
        });
    }
    if (!TryGetUserId(principal, out var currentUserId))
    {
        return Results.Unauthorized();
    }

    var user = await db.Users.FindAsync(id);
    if (user is null)
    {
        return Results.NotFound();
    }

    try
    {
        user.ChangeRole(request.Role, currentUserId);
    }
    catch (DomainException exception)
    {
        return Results.Conflict(new { message = exception.Message });
    }

    await db.SaveChangesAsync();
    return Results.Ok(UserResponse.From(user));
}).WithName("ChangeUserRole");

users.MapPatch("/{id:guid}/status", async (Guid id, ChangeStatusRequest request, ClaimsPrincipal principal, AppDbContext db) =>
{
    if (!TryGetUserId(principal, out var currentUserId))
    {
        return Results.Unauthorized();
    }

    var user = await db.Users.FindAsync(id);
    if (user is null)
    {
        return Results.NotFound();
    }

    try
    {
        user.SetActive(request.IsActive, currentUserId);
    }
    catch (DomainException exception)
    {
        return Results.Conflict(new { message = exception.Message });
    }

    await db.SaveChangesAsync();
    return Results.Ok(UserResponse.From(user));
}).WithName("ChangeUserStatus");

var promotions = app.MapGroup("/api/promotions").WithTags("Promoções");

promotions.MapGet("/", async (AppDbContext db) =>
{
    var now = DateTime.UtcNow;
    var activePromotions = await db.Promotions.AsNoTracking()
        .Where(promotion => promotion.StartsAt <= now && promotion.EndsAt >= now)
        .OrderBy(promotion => promotion.EndsAt)
        .Select(promotion => new
        {
            promotion.Id,
            promotion.Name,
            promotion.Description,
            promotion.DiscountPercent,
            promotion.StartsAt,
            promotion.EndsAt,
            promotion.GameId,
            GameTitle = promotion.Game == null ? null : promotion.Game.Title
        })
        .ToListAsync();
    return Results.Ok(activePromotions);
}).WithName("GetPromotions");

promotions.MapPost("/", async (CreatePromotionRequest request, AppDbContext db) =>
{
    var errors = Validate(request);
    if (errors.Count > 0)
    {
        return Results.ValidationProblem(errors);
    }
    if (request.GameId.HasValue && !await db.Games.AnyAsync(game => game.Id == request.GameId.Value))
    {
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            ["gameId"] = ["O jogo informado não existe."]
        });
    }

    // Desconto e período são invariantes da entidade; violações viram 400 pelo ErrorHandlingMiddleware.
    var promotion = new Promotion(
        request.Name,
        request.Description,
        request.DiscountPercent,
        AsUtc(request.StartsAt),
        AsUtc(request.EndsAt),
        request.GameId);
    db.Promotions.Add(promotion);
    await db.SaveChangesAsync();
    return Results.Created($"/api/promotions/{promotion.Id}", new
    {
        promotion.Id,
        promotion.Name,
        promotion.Description,
        promotion.DiscountPercent,
        promotion.StartsAt,
        promotion.EndsAt,
        promotion.GameId
    });
})
    .RequireAuthorization(policy => policy.RequireRole(nameof(UserRole.Admin)))
    .WithName("CreatePromotion");

app.Run();

static Dictionary<string, string[]> Validate(object model)
{
    var validationResults = new List<ValidationResult>();
    Validator.TryValidateObject(model, new ValidationContext(model), validationResults, validateAllProperties: true);
    return validationResults
        .SelectMany(result => result.MemberNames.DefaultIfEmpty(string.Empty)
            .Select(member => new
            {
                Member = System.Text.Json.JsonNamingPolicy.CamelCase.ConvertName(member),
                Error = result.ErrorMessage ?? "Valor inválido."
            }))
        .GroupBy(item => item.Member)
        .ToDictionary(group => group.Key, group => group.Select(item => item.Error).ToArray());
}

static bool TryGetUserId(ClaimsPrincipal principal, out Guid userId) =>
    Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out userId);

static bool IsSqliteUniqueConstraint(DbUpdateException exception) =>
    exception.InnerException is SqliteException
    {
        SqliteErrorCode: 19,
        SqliteExtendedErrorCode: 1555 or 2067
    };

static DateTime AsUtc(DateTime value) => value.Kind switch
{
    DateTimeKind.Utc => value,
    DateTimeKind.Local => value.ToUniversalTime(),
    _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
};

static async Task InitializeDatabaseAsync(WebApplication app)
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();

    var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
    var email = configuration["Admin:Email"];
    var password = configuration["Admin:Password"];
    if (string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(password))
    {
        app.Logger.LogWarning("Administrador inicial não configurado. Defina Admin__Email e Admin__Password.");
        return;
    }
    if (!EmailPolicy.IsValid(email) || string.IsNullOrWhiteSpace(password) || !PasswordPolicy.IsValid(password))
    {
        throw new InvalidOperationException("Configure Admin__Email válido e Admin__Password que atenda à política de senha.");
    }

    var admin = new User("Administrador", email!, string.Empty, UserRole.Admin);
    if (await db.Users.AnyAsync(user => user.Email == admin.Email))
    {
        return;
    }

    var hasher = scope.ServiceProvider.GetRequiredService<PasswordHasher<User>>();
    admin.SetPasswordHash(hasher.HashPassword(admin, password));
    db.Users.Add(admin);
    await db.SaveChangesAsync();
    app.Logger.LogInformation("Conta administrativa inicial criada.");
}

public partial class Program;
