using Aplicacao.Solicitacoes;
using Aplicacao.Comprovantes;
using Infra;
using Importacao;
using Lote;
using Xunit;
public class Perguntas
{
    [Fact]
    public void DoisValores()
    {
        using var host = new Cenario();
        var banco = host.Banco;
        var caso = new Solicitar(new Registro(banco));
        Assert.Equal(Situacao.Registrado, caso.Executar(43, "lia", Canal.Arquivo).Situacao);
        Assert.Equal(Situacao.Registrado, caso.Executar(41, "lia", Canal.Http).Situacao);
        var recibo = new Emitir(new Pagamentos(banco), new DecimalBrasileiro());
        Assert.Equal("Despesa 41 | R$ 42,80", recibo.Executar(41, "lia"));
        Assert.Equal("Despesa 43 | R$ 8,70", recibo.Executar(43, "lia"));
        Assert.Equal("Despesa 41 | R$ 42,80", recibo.Executar(41, "lia"));
        Assert.Null(recibo.Executar(41, "rui"));
        Assert.Equal(2, new Extrato(banco).Listar("lia").Count);
    }
    [Fact]
    public void TitularDiferente()
    {
        using var host = new Cenario();
        var banco = host.Banco;
        var caso = new Solicitar(new Registro(banco));
        Assert.Equal(Situacao.Registrado, caso.Executar(42, "rui", Canal.Arquivo).Situacao);
        Assert.Equal(Situacao.Repetido, caso.Executar(42, "rui", Canal.Http).Situacao);
        using var db = banco.Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT operador||':'||canal FROM auditoria WHERE codigo=42";
        Assert.Equal("rui:Arquivo", cmd.ExecuteScalar());
    }
    [Fact]
    public void SoUmaLinha()
    {
        var dados = new Memoria();
        var r = new Importar(new Solicitar(dados)).Executar(new StringReader("{\"despesa\":41}\n{\"despesa\":43}"), "lia");
        Assert.False(dados.Obter(41)!.Reembolsada);
        Assert.False(dados.Obter(43)!.Reembolsada);
        using var it = r.GetEnumerator();
        Assert.True(it.MoveNext());
        Assert.Equal(new Retorno(1, 41, Situacao.Registrado), it.Current);
        Assert.True(dados.Obter(41)!.Reembolsada);
        Assert.False(dados.Obter(43)!.Reembolsada);
        Assert.True(it.MoveNext());
        Assert.True(dados.Obter(43)!.Reembolsada);
        Assert.False(it.MoveNext());
    }
    [Fact]
    public async Task GanhadorAssociado()
    {
        using var host = new Cenario();
        var banco = host.Banco;
        using var rendezvous = new Barrier(2);
        var ct = TestContext.Current.CancellationToken;
        var r = await Task.WhenAll(CanalReal(Canal.Http), CanalReal(Canal.Arquivo));
        var vencedor = Assert.Single(r.Where(x => x.s.Situacao == Situacao.Registrado));
        Assert.Single(r.Where(x => x.s.Situacao == Situacao.Repetido));
        var pago = Assert.Single(new Extrato(banco).Listar("lia"));
        Assert.Equal(new LinhaExtrato(41, 4280, vencedor.canal.ToString()), pago);
        Task<(Canal canal, Resposta s)> CanalReal(Canal canal) => Task.Run(() => (canal, new Solicitar(new DepoisDaLeitura(new Registro(banco), rendezvous)).Executar(41, "lia", canal)), ct);
    }
    private sealed class DepoisDaLeitura(IRegistro interno, Barrier ambos) : IRegistro
    {
        public Dominio.Despesa? Obter(int c)
        {
            var item = interno.Obter(c);
            if (!ambos.SignalAndWait(TimeSpan.FromSeconds(10))) throw new Exception("faltou concorrente");
            return item;
        }
        public bool TentarGravar(Dominio.Lancamento x, string p, Canal c) => interno.TentarGravar(x, p, c);
    }
}
