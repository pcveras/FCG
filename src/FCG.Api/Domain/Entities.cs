namespace FCG.Api.Domain;

public enum UserRole
{
    User,
    Admin
}

public sealed class User
{
    private User() { }

    public User(string name, string email, string passwordHash, UserRole role = UserRole.User)
    {
        var trimmedName = (name ?? string.Empty).Trim();
        if (trimmedName.Length is < 2 or > 120)
        {
            throw new DomainException("name", "O nome deve ter entre 2 e 120 caracteres.");
        }
        if (!EmailPolicy.IsValid(email))
        {
            throw new DomainException("email", "Informe um e-mail em formato válido.");
        }

        Id = Guid.NewGuid();
        Name = trimmedName;
        Email = EmailPolicy.Normalize(email);
        PasswordHash = passwordHash;
        Role = role;
        IsActive = true;
        CreatedAt = DateTime.UtcNow;
    }

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public UserRole Role { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public void SetPasswordHash(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new DomainException("password", "O hash da senha é obrigatório.");
        }
        PasswordHash = passwordHash;
    }

    /// <summary>Um administrador não pode alterar o próprio papel.</summary>
    public void ChangeRole(UserRole role, Guid changedBy)
    {
        if (!Enum.IsDefined(role))
        {
            throw new DomainException("role", "O papel informado não é válido.");
        }
        if (changedBy == Id)
        {
            throw new DomainException("role", "Não é permitido alterar o próprio papel administrativo.");
        }
        Role = role;
    }

    /// <summary>Um administrador não pode desativar a própria conta.</summary>
    public void SetActive(bool isActive, Guid changedBy)
    {
        if (!isActive && changedBy == Id)
        {
            throw new DomainException("isActive", "Não é permitido desativar a própria conta administrativa.");
        }
        IsActive = isActive;
    }
}

public sealed class Game
{
    public const decimal MaxPrice = 100_000m;

    private Game() { }

    public Game(string title, string description, decimal price)
    {
        var trimmedTitle = (title ?? string.Empty).Trim();
        if (trimmedTitle.Length is < 2 or > 120)
        {
            throw new DomainException("title", "O título deve ter entre 2 e 120 caracteres.");
        }
        var trimmedDescription = (description ?? string.Empty).Trim();
        if (trimmedDescription.Length > 2000)
        {
            throw new DomainException("description", "A descrição deve ter no máximo 2000 caracteres.");
        }
        if (price is < 0 or > MaxPrice)
        {
            throw new DomainException("price", "O preço deve estar entre 0 e 100.000.");
        }

        Id = Guid.NewGuid();
        Title = trimmedTitle;
        Description = trimmedDescription;
        Price = decimal.Round(price, 2);
        CreatedAt = DateTime.UtcNow;
    }

    public Guid Id { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public decimal Price { get; private set; }
    public DateTime CreatedAt { get; private set; }

    /// <summary>
    /// Maior desconto entre as promoções vigentes que se aplicam ao jogo, ou nulo se não houver.
    /// </summary>
    public decimal? BestDiscount(IEnumerable<Promotion> promotions, DateTime now) =>
        promotions
            .Where(promotion => promotion.AppliesTo(Id) && promotion.IsActive(now))
            .Select(promotion => (decimal?)promotion.DiscountPercent)
            .Max();

    public decimal PriceWithDiscount(decimal? discountPercent) =>
        discountPercent is null
            ? Price
            : decimal.Round(Price * (1 - discountPercent.Value / 100m), 2, MidpointRounding.AwayFromZero);
}

public sealed class UserGame
{
    private UserGame() { }

    public UserGame(Guid userId, Guid gameId)
    {
        UserId = userId;
        GameId = gameId;
        AcquiredAt = DateTime.UtcNow;
    }

    public Guid UserId { get; private set; }
    public User User { get; private set; } = null!;
    public Guid GameId { get; private set; }
    public Game Game { get; private set; } = null!;
    public DateTime AcquiredAt { get; private set; }

    /// <summary>
    /// Cria a aquisição somente quando o jogo ainda não pertence à biblioteca.
    /// </summary>
    public static UserGame Acquire(Guid userId, Guid gameId, IEnumerable<Guid> ownedGameIds)
    {
        if (ownedGameIds.Contains(gameId))
        {
            throw new DomainException("gameId", "Este jogo já está na sua biblioteca.");
        }
        return new UserGame(userId, gameId);
    }
}

public sealed class Promotion
{
    public const decimal MinDiscount = 0.01m;
    public const decimal MaxDiscount = 100m;

    private Promotion() { }

    public Promotion(string name, string description, decimal discountPercent, DateTime startsAt, DateTime endsAt, Guid? gameId)
    {
        var trimmedName = (name ?? string.Empty).Trim();
        if (trimmedName.Length is < 2 or > 120)
        {
            throw new DomainException("name", "O nome deve ter entre 2 e 120 caracteres.");
        }
        var trimmedDescription = (description ?? string.Empty).Trim();
        if (trimmedDescription.Length > 500)
        {
            throw new DomainException("description", "A descrição deve ter no máximo 500 caracteres.");
        }
        if (discountPercent is < MinDiscount or > MaxDiscount)
        {
            throw new DomainException("discountPercent", "O desconto deve estar entre 0,01% e 100%.");
        }
        if (startsAt >= endsAt)
        {
            throw new DomainException("endsAt", "A data final deve ser posterior à data inicial.");
        }

        Id = Guid.NewGuid();
        Name = trimmedName;
        Description = trimmedDescription;
        DiscountPercent = discountPercent;
        StartsAt = startsAt;
        EndsAt = endsAt;
        GameId = gameId;
    }

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public decimal DiscountPercent { get; private set; }
    public DateTime StartsAt { get; private set; }
    public DateTime EndsAt { get; private set; }
    public Guid? GameId { get; private set; }
    public Game? Game { get; private set; }

    public bool IsActive(DateTime now) => StartsAt <= now && now <= EndsAt;

    /// <summary>Promoção sem jogo vinculado vale para todo o catálogo.</summary>
    public bool AppliesTo(Guid gameId) => GameId is null || GameId == gameId;
}
