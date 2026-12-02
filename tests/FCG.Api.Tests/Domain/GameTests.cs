using FCG.Api.Domain;
using Xunit;

namespace FCG.Api.Tests.Domain;

public sealed class GameTests
{
    [Fact]
    public void CreatesGameWithTrimmedDataAndPriceInCents()
    {
        var game = new Game("  Kotlin Kingdom ", " Aventura mobile ", 49.999m);

        Assert.NotEqual(Guid.Empty, game.Id);
        Assert.Equal("Kotlin Kingdom", game.Title);
        Assert.Equal("Aventura mobile", game.Description);
        Assert.Equal(50.00m, game.Price);
    }

    [Fact]
    public void AllowsFreeGame()
    {
        Assert.Equal(0m, new Game("Free Lab", "Gratuito", 0m).Price);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" A ")]
    public void RejectsTitleTooShort(string title)
    {
        var exception = Assert.Throws<DomainException>(() => new Game(title, "Descrição", 10m));
        Assert.Equal("title", exception.Field);
    }

    [Theory]
    [InlineData(-0.01)]
    [InlineData(100000.01)]
    public void RejectsPriceOutOfRange(decimal price)
    {
        var exception = Assert.Throws<DomainException>(() => new Game("Preço inválido", "Descrição", price));
        Assert.Equal("price", exception.Field);
    }

    [Fact]
    public void RejectsDescriptionTooLong()
    {
        var exception = Assert.Throws<DomainException>(() => new Game("Longo", new string('x', 2001), 10m));
        Assert.Equal("description", exception.Field);
    }
}
