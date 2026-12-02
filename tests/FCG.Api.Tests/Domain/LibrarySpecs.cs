using FCG.Api.Domain;
using Xunit;

namespace FCG.Api.Tests.Domain;

public sealed class LibrarySpecs
{
    [Fact]
    public void Dado_jogo_fora_da_biblioteca_Quando_adquirir_Entao_a_aquisicao_e_registrada()
    {
        var userId = Guid.NewGuid();
        var gameId = Guid.NewGuid();

        var acquisition = UserGame.Acquire(userId, gameId, [Guid.NewGuid()]);

        Assert.Equal(userId, acquisition.UserId);
        Assert.Equal(gameId, acquisition.GameId);
        Assert.True(acquisition.AcquiredAt <= DateTime.UtcNow);
    }

    [Fact]
    public void Dado_jogo_ja_na_biblioteca_Quando_adquirir_novamente_Entao_a_operacao_e_rejeitada()
    {
        var gameId = Guid.NewGuid();

        var exception = Assert.Throws<DomainException>(() => UserGame.Acquire(Guid.NewGuid(), gameId, [gameId]));

        Assert.Equal("gameId", exception.Field);
    }
}
