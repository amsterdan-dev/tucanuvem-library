using Xunit;

public class HistoriaTests
{
    private readonly Fato inicio = new(1, Guid.NewGuid(), 3, null);

    [Fact]
    public void TrocaDeDona()
    {
        var fim = Escrita.Repor([inicio]).Decidir(new(Guid.NewGuid(), 3, 1, inicio.Operacao));
        Assert.NotNull(fim);
        Fato[] fatos = [inicio, fim, new(3, Guid.NewGuid(), 3, null)];
        Assert.Null(Escrita.Repor(fatos).Decidir(new(Guid.NewGuid(), 3, 3, inicio.Operacao)));
        Assert.DoesNotContain(3, Consulta.Montar(fatos).Livres);
        Assert.Contains(3, Consulta.Montar(fatos.Take(2)).Livres);
    }

    [Fact]
    public void ProporNaoAplica()
    {
        var s = Escrita.Repor([inicio]);
        var p = new Pedido(Guid.NewGuid(), 2, 1);
        Assert.Equal(new Fato(2, p.Operacao, 2, null), s.Decidir(p));
        Assert.Equal(1, s.Versao);
    }

    [Fact]
    public void Lacuna()
        => Assert.Throws<InvalidDataException>(() => Escrita.Repor([inicio with { Versao = 2 }]));

    [Fact]
    public void Orfao()
        => Assert.Throws<InvalidDataException>(() =>
            Escrita.Repor([inicio with { Cancelada = Guid.NewGuid() }]));

    [Fact]
    public void Duplicada()
        => Assert.Throws<InvalidDataException>(() =>
            Escrita.Repor([inicio, new(2, Guid.NewGuid(), 3, null)]));
}
