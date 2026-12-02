using FCG.Api.Domain;
using Xunit;

namespace FCG.Api.Tests.Domain;

public sealed class PasswordPolicyTests
{
    [Theory]
    [InlineData("Senha123!")]
    [InlineData("ab12#xyz")]
    public void AcceptsPasswordWithLettersNumbersAndSpecialCharacter(string password)
    {
        Assert.True(PasswordPolicy.IsValid(password));
    }

    [Theory]
    [InlineData("Ab1!")]
    [InlineData("somenteletras")]
    [InlineData("12345678")]
    [InlineData("Senha1234")]
    [InlineData("")]
    public void RejectsPasswordMissingMinimumOrRequiredCharacterTypes(string password)
    {
        Assert.False(PasswordPolicy.IsValid(password));
    }
}
