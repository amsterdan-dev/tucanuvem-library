public record Visita(string Servico, string Local, int? Quantidade, string Trecho);
public record Ordem(string Local, int Quantidade, int Unitario, int Total);

public class Prestadora(string empresa)
{
    public Ordem? Conferir(string contrato, string texto, Visita v, bool confirmado)
    {
        int? preco = (empresa, contrato, v.Servico) switch {
            ("Brisa","L1","limpeza") => 9000,
            ("Serra","L1","limpeza") => 24000,
            _ => null
        };
        var apoio = Apoio.Localizar(1,"local e quantidade",texto,v.Trecho);
        if (!confirmado || apoio.Inicio == null || preco == null ||
            v.Local != "recepção" || !v.Trecho.Contains(v.Local, StringComparison.Ordinal) ||
            v.Quantidade is not (>= 1 and <= 999)) return null;
        var linha = new Linha(v.Quantidade.Value, 1, preco.Value);
        return new(v.Local, linha.Quantidade, linha.Centavos, linha.Total);
    }
}

public class Manutencao
{
    const string Texto = "Na vistoria foram oito aparelhos. Preciso de orçamento para limpar só os três da recepção.";
    readonly Visita atual = new("limpeza","recepção",3,"três da recepção");

    [Fact]
    public void CobraOServicoAtual()
    {
        var empresa = new Prestadora("Brisa");
        var ordem = empresa.Conferir("L1",Texto,atual,true)!;
        Assert.Equal(3, ordem.Quantidade);
        Assert.Equal(9000, ordem.Unitario);
        Assert.Equal(27000, ordem.Total);
        Assert.Null(empresa.Conferir("L2",Texto,atual,true));
        Assert.Null(empresa.Conferir("L1",Texto,atual,false));
        Assert.Null(empresa.Conferir("L1","Na vistoria foram oito aparelhos.",atual,true));
        Assert.Null(empresa.Conferir("L1",Texto,atual with { Quantidade = null },true));
    }

    [Fact]
    public void MesmoTotalDuasCausas()
    {
        var erroHumano = new Prestadora("Brisa").Conferir("L1", Texto,
            atual with { Quantidade = 8 }, true)!;
        var outroContrato = new Prestadora("Serra").Conferir("L1", Texto, atual, true)!;
        Assert.Equal(72000, erroHumano.Total);
        Assert.Equal(erroHumano.Total, outroContrato.Total);
        Assert.NotEqual(erroHumano.Quantidade, outroContrato.Quantidade);
        Assert.NotEqual(erroHumano.Unitario, outroContrato.Unitario);
    }
}
