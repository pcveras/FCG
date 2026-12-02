namespace FCG.Api.Domain;

/// <summary>
/// Violação de uma regra de negócio. O campo indica qual dado de entrada originou o erro.
/// </summary>
public sealed class DomainException(string field, string message) : Exception(message)
{
    public string Field { get; } = field;
}
