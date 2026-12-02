using FCG.Api.Domain;
using Xunit;

namespace FCG.Api.Tests.Domain;

public sealed class EmailPolicyTests
{
    [Theory]
    [InlineData("aluno@fiap.com.br")]
    [InlineData("Nome.Sobrenome+jogos@alura.com")]
    [InlineData("  admin@fcg.local.dev  ")]
    public void AcceptsWellFormedEmail(string email)
    {
        Assert.True(EmailPolicy.IsValid(email));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    [InlineData("sem-arroba.com")]
    [InlineData("usuario@")]
    [InlineData("usuario@dominio")]
    [InlineData("dois@@dominio.com")]
    [InlineData("com espaco@dominio.com")]
    public void RejectsMalformedEmail(string? email)
    {
        Assert.False(EmailPolicy.IsValid(email));
    }

    [Fact]
    public void NormalizesToTrimmedLowerCase()
    {
        Assert.Equal("aluno@fiap.com.br", EmailPolicy.Normalize("  Aluno@FIAP.com.BR "));
    }
}
