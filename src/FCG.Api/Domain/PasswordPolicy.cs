namespace FCG.Api.Domain;

public static class PasswordPolicy
{
    public const int MinLength = 8;

    public const string Requirement =
        "A senha deve ter ao menos 8 caracteres, incluindo letras, números e caracteres especiais.";

    public static bool IsValid(string? password) =>
        password is { Length: >= MinLength }
        && password.Any(char.IsLetter)
        && password.Any(char.IsDigit)
        && password.Any(character => !char.IsLetterOrDigit(character) && !char.IsWhiteSpace(character));
}
