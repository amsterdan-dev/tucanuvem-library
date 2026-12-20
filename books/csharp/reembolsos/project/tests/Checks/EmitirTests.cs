using System.Net;
using Aplicacao.Comprovantes;
using Aplicacao.Solicitacoes;
using Dominio;
using Infra;
using Xunit;

public class EmitirTests
{
    private sealed class Espiao : IEmissor
    {
        public int Chamadas { get; private set; }

        public string Formatar(Lancamento item)
        {
            Chamadas++;
            return $"teste-{item.Centavos}";
        }
    }

    [Theory]
    [InlineData("rui", 41)]
    [InlineData("lia", 43)]
    [InlineData("lia", 999)]
    public void SemPagamentoProprioNaoEmite(string nome, int codigo)
    {
        using var host = new Cenario();
        new Solicitar(new Registro(host.Banco)).Executar(41, "lia");
        var espiao = new Espiao();
        var emitir = new Emitir(new Pagamentos(host.Banco), espiao);
        Assert.Null(emitir.Executar(codigo, nome));
        Assert.Equal(0, espiao.Chamadas);
    }

    [Fact]
    public void FormataSomenteOConfirmado()
    {
        using var host = new Cenario();
        new Solicitar(new Registro(host.Banco)).Executar(41, "lia");
        var fonte = new Pagamentos(host.Banco);
        var espiao = new Espiao();
        Assert.Equal("teste-4280", new Emitir(fonte, espiao).Executar(41, "lia"));
        Assert.Equal(1, espiao.Chamadas);
        var simples = new Emitir(fonte, new Simples());
        Assert.Equal("Despesa 41 | 4280 centavos", simples.Executar(41, "lia"));
    }

    [Fact]
    public async Task BaixaSemPagarDeNovo()
    {
        using var host = new Cenario();
        using var http = host.Cliente();
        using var outro = host.Cliente("rui");
        var ct = TestContext.Current.CancellationToken;
        using var r = await http.PostAsync("/despesas/41/reembolsos", null, ct);
        r.EnsureSuccessStatusCode();
        const string url = "/meus-reembolsos/41/comprovante";
        using var negado = await outro.GetAsync(url, ct);
        Assert.Equal(HttpStatusCode.NotFound, negado.StatusCode);
        var texto = await http.GetStringAsync(url, ct);
        Assert.Contains("Despesa 41", texto);
        Assert.Equal(texto, await http.GetStringAsync(url, ct));
        Assert.Single(new Extrato(host.Banco).Listar("lia"));
        using var pago = await outro.PostAsync("/despesas/42/reembolsos", null, ct);
        pago.EnsureSuccessStatusCode();
        const string deRui = "/meus-reembolsos/42/comprovante";
        using var semAcesso = await http.GetAsync(deRui, ct);
        Assert.Equal(HttpStatusCode.NotFound, semAcesso.StatusCode);
        Assert.Equal("Despesa 42 | R$ 155,00", await outro.GetStringAsync(deRui, ct));
        using var tentativa = await outro.PostAsync("/despesas/42/reembolsos", null, ct);
        Assert.Equal(HttpStatusCode.Conflict, tentativa.StatusCode);
        Assert.Equal(new LinhaExtrato(42, 15500, "Http"),
            Assert.Single(new Extrato(host.Banco).Listar("rui")));
    }

    [Fact]
    public void DoisValores()
    {
        using var host = new Cenario();
        var banco = host.Banco;
        var caso = new Solicitar(new Registro(banco));
        Assert.Equal(Situacao.Registrado, caso.Executar(43, "lia", Canal.Arquivo).Situacao);
        Assert.Equal(Situacao.Registrado, caso.Executar(41, "lia", Canal.Http).Situacao);
        var extrato = new Extrato(banco);
        var antes = extrato.Listar("lia").ToArray();
        Assert.Equal(new LinhaExtrato[] {
            new(41, 4280, "Http"), new(43, 870, "Arquivo")
        }, antes);
        var recibo = new Emitir(new Pagamentos(banco), new Simples());
        Assert.Equal("Despesa 41 | 4280 centavos", recibo.Executar(41, "lia"));
        Assert.Equal("Despesa 43 | 870 centavos", recibo.Executar(43, "lia"));
        Assert.Equal("Despesa 41 | 4280 centavos", recibo.Executar(41, "lia"));
        Assert.Null(recibo.Executar(41, "rui"));
        Assert.Equal(antes, extrato.Listar("lia").ToArray());

        using var db = banco.Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "INSERT INTO pagamentos VALUES (42, 15000)";
        cmd.ExecuteNonQuery();
        Assert.Equal("Despesa 42 | 15000 centavos", recibo.Executar(42, "rui"));
        Assert.Null(recibo.Executar(42, "lia"));
    }
}
