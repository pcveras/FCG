using FCG.Api.Domain;
using Xunit;

namespace FCG.Api.Tests.Domain;

/// <summary>
/// Módulo de promoções especificado em estilo BDD (Dado / Quando / Então).
/// As especificações foram escritas antes da regra no domínio (ciclo TDD: vermelho, verde, refatorar).
/// </summary>
public sealed class PromotionSpecs
{
    private static readonly DateTime Now = new(2026, 12, 2, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Dado_periodo_valido_Quando_criar_promocao_Entao_ela_fica_vigente_dentro_do_intervalo()
    {
        var promotion = new Promotion("Black Friday", "Desconto geral", 25m, Now.AddDays(-1), Now.AddDays(1), null);

        Assert.True(promotion.IsActive(Now));
        Assert.False(promotion.IsActive(Now.AddDays(-2)));
        Assert.False(promotion.IsActive(Now.AddDays(2)));
    }

    [Fact]
    public void Dado_limites_do_periodo_Quando_consultar_vigencia_Entao_inicio_e_fim_sao_inclusivos()
    {
        var promotion = new Promotion("Relâmpago", "Uma hora", 10m, Now, Now.AddHours(1), null);

        Assert.True(promotion.IsActive(Now));
        Assert.True(promotion.IsActive(Now.AddHours(1)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(100.01)]
    public void Dado_desconto_fora_da_faixa_Quando_criar_promocao_Entao_ela_e_rejeitada(decimal discount)
    {
        var exception = Assert.Throws<DomainException>(() =>
            new Promotion("Inválida", "Desconto fora da faixa", discount, Now, Now.AddDays(1), null));

        Assert.Equal("discountPercent", exception.Field);
    }

    [Fact]
    public void Dado_data_final_anterior_ou_igual_a_inicial_Quando_criar_promocao_Entao_ela_e_rejeitada()
    {
        var reversed = Assert.Throws<DomainException>(() =>
            new Promotion("Invertida", "Datas trocadas", 10m, Now, Now.AddDays(-1), null));
        var empty = Assert.Throws<DomainException>(() =>
            new Promotion("Vazia", "Mesmo instante", 10m, Now, Now, null));

        Assert.Equal("endsAt", reversed.Field);
        Assert.Equal("endsAt", empty.Field);
    }

    [Fact]
    public void Dado_promocao_sem_jogo_Quando_verificar_aplicacao_Entao_vale_para_todo_o_catalogo()
    {
        var promotion = new Promotion("Catálogo", "Tudo com desconto", 10m, Now, Now.AddDays(1), null);

        Assert.True(promotion.AppliesTo(Guid.NewGuid()));
    }

    [Fact]
    public void Dado_promocao_de_um_jogo_Quando_verificar_aplicacao_Entao_vale_somente_para_ele()
    {
        var game = new Game("Algoritmos Quest", "RPG de lógica", 100m);
        var promotion = new Promotion("Lançamento", "Só este jogo", 30m, Now, Now.AddDays(1), game.Id);

        Assert.True(promotion.AppliesTo(game.Id));
        Assert.False(promotion.AppliesTo(Guid.NewGuid()));
    }

    [Fact]
    public void Dado_varias_promocoes_vigentes_Quando_calcular_desconto_do_jogo_Entao_prevalece_o_maior()
    {
        var game = new Game("Cloud Defender", "Estratégia em nuvem", 80m);
        var promotions = new[]
        {
            new Promotion("Catálogo", "Geral", 10m, Now.AddDays(-1), Now.AddDays(1), null),
            new Promotion("Específica", "Do jogo", 40m, Now.AddDays(-1), Now.AddDays(1), game.Id),
            new Promotion("Outro jogo", "Não se aplica", 90m, Now.AddDays(-1), Now.AddDays(1), Guid.NewGuid()),
            new Promotion("Expirada", "Já terminou", 70m, Now.AddDays(-10), Now.AddDays(-5), null)
        };

        var discount = game.BestDiscount(promotions, Now);

        Assert.Equal(40m, discount);
        Assert.Equal(48m, game.PriceWithDiscount(discount));
    }

    [Fact]
    public void Dado_nenhuma_promocao_vigente_Quando_calcular_desconto_Entao_o_preco_e_o_regular()
    {
        var game = new Game("Data Racer", "Corrida com SQL", 59.90m);
        var expired = new Promotion("Antiga", "Terminou", 50m, Now.AddDays(-3), Now.AddDays(-1), null);

        var discount = game.BestDiscount([expired], Now);

        Assert.Null(discount);
        Assert.Equal(59.90m, game.PriceWithDiscount(discount));
    }

    [Fact]
    public void Dado_desconto_fracionado_Quando_calcular_preco_final_Entao_arredonda_para_centavos()
    {
        var game = new Game("Byte Puzzle", "Quebra-cabeça", 19.99m);

        Assert.Equal(13.39m, game.PriceWithDiscount(33m));
        Assert.Equal(0m, game.PriceWithDiscount(100m));
    }
}
