using System.ComponentModel.DataAnnotations;
using FCG.Api.Domain;

namespace FCG.Api.Contracts;

public sealed record RegisterRequest(
    [property: Required(ErrorMessage = "O nome é obrigatório."),
               StringLength(120, MinimumLength = 2, ErrorMessage = "O nome deve ter entre 2 e 120 caracteres.")] string Name,
    [property: Required(ErrorMessage = "O e-mail é obrigatório."),
               StringLength(254, ErrorMessage = "O e-mail deve ter no máximo 254 caracteres.")] string Email,
    [property: Required(ErrorMessage = "A senha é obrigatória.")] string Password);

public sealed record LoginRequest(
    [property: Required(ErrorMessage = "O e-mail é obrigatório."),
               EmailAddress(ErrorMessage = "Informe um e-mail em formato válido.")] string Email,
    [property: Required(ErrorMessage = "A senha é obrigatória.")] string Password);

public sealed record CreateGameRequest(
    [property: Required(ErrorMessage = "O título é obrigatório."),
               StringLength(120, MinimumLength = 2, ErrorMessage = "O título deve ter entre 2 e 120 caracteres.")] string Title,
    [property: Required(ErrorMessage = "A descrição é obrigatória."),
               StringLength(2000, ErrorMessage = "A descrição deve ter no máximo 2000 caracteres.")] string Description,
    [property: Range(0, 100000, ErrorMessage = "O preço deve estar entre 0 e 100.000.")] decimal Price);

public sealed record CreatePromotionRequest(
    [property: Required(ErrorMessage = "O nome é obrigatório."),
               StringLength(120, MinimumLength = 2, ErrorMessage = "O nome deve ter entre 2 e 120 caracteres.")] string Name,
    [property: Required(ErrorMessage = "A descrição é obrigatória."),
               StringLength(500, ErrorMessage = "A descrição deve ter no máximo 500 caracteres.")] string Description,
    decimal DiscountPercent,
    DateTime StartsAt,
    DateTime EndsAt,
    Guid? GameId);

public sealed record ChangeRoleRequest(UserRole Role);
public sealed record ChangeStatusRequest(bool IsActive);

public sealed record UserResponse(Guid Id, string Name, string Email, UserRole Role, bool IsActive, DateTime CreatedAt)
{
    public static UserResponse From(User user) =>
        new(user.Id, user.Name, user.Email, user.Role, user.IsActive, user.CreatedAt);
}

public sealed record GameResponse(Guid Id, string Title, string Description, decimal Price, decimal? DiscountPercent)
{
    public static GameResponse From(Game game, decimal? discountPercent = null) =>
        new(game.Id, game.Title, game.Description, game.Price, discountPercent);
}
