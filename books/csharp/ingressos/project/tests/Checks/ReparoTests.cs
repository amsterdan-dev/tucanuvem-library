using Microsoft.AspNetCore.Hosting;
using System.Net;
using System.Net.Http.Json;
using Xunit;

public class ReparoTests
{
    private readonly Guid id = Guid.NewGuid();

    [Fact]
    public async Task CorrigeMesmoNaMesmaVersao()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fonte = Banco.Abrir("provas");
        var banco = new Banco(fonte);
        var painel = new Projetor(fonte, banco);
        var f = new Fato(1, Guid.NewGuid(), 3, null);
        await banco.Adicionar(id, f, ct);
        await painel.Avancar(id, ct);
        await using var cmd = fonte.CreateCommand("UPDATE mapas SET livres=ARRAY[3] WHERE sessao=$1");
        cmd.Parameters.AddWithValue(id);
        await cmd.ExecuteNonQueryAsync(ct);
        var ruim = await painel.Avancar(id, ct);
        Assert.Equal([3], ruim.Livres);
        await painel.Avancar(id, ct, refazer: true);
        var bom = await painel.Ler(id, ct);
        Assert.Equal([1, 2, 4], bom.Livres);
        cmd.CommandText = "UPDATE mapas SET livres=ARRAY[1,NULL,4] WHERE sessao=$1";
        Assert.Equal(1, await cmd.ExecuteNonQueryAsync(ct));
        await painel.Avancar(id, ct, refazer: true);
        var corrigido = await painel.Ler(id, ct);
        Assert.Equal(1, corrigido.Versao);
        Assert.Equal([1, 2, 4], corrigido.Livres);
        Assert.Equal(f, Assert.Single(await banco.Listar(id, ct)));
    }

    [Fact]
    public async Task ReservaSemOperacao()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fonte = Banco.Abrir("provas");
        var banco = new Banco(fonte);
        var painel = new Projetor(fonte, banco);
        Assert.True(await banco.Adicionar(id, new(1, Guid.NewGuid(), 3, null), ct));
        await painel.Avancar(id, ct);

        Assert.True(await banco.Adicionar(id, new(2, Guid.Empty, 1, null), ct));
        await Assert.ThrowsAsync<InvalidDataException>(() => painel.Avancar(id, ct));
        await Assert.ThrowsAsync<InvalidDataException>(() => painel.Avancar(id, ct, refazer: true));
        var salvo = await painel.Ler(id, ct);
        Assert.Equal(1, salvo.Versao);
        Assert.Equal([1, 2, 4], salvo.Livres);
    }

    [Fact]
    public async Task DesfazPrimeiraLinha()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fonte = Banco.Abrir("provas");
        var banco = new Banco(fonte);
        var painel = new Projetor(fonte, banco);
        await banco.Adicionar(id, new(1, Guid.NewGuid(), 1, null), ct);
        var indevida = new Fato(2, Guid.NewGuid(), 1, Guid.NewGuid());
        await banco.Adicionar(id, indevida, ct);
        await Assert.ThrowsAsync<InvalidDataException>(() => new Bilheteria(banco).Ver(id, ct));
        var segundaVia = new Pedido(indevida.Operacao, 1, 1, indevida.Cancelada);
        await Assert.ThrowsAsync<InvalidDataException>(() =>
            new Bilheteria(banco).Executar(id, segundaVia, ct));
        await Assert.ThrowsAsync<InvalidDataException>(() => painel.Avancar(id, ct, refazer: true));
        await using var cmd = fonte.CreateCommand("SELECT count(*) FROM mapas WHERE sessao=$1");
        cmd.Parameters.AddWithValue(id);
        Assert.Equal(0L, await cmd.ExecuteScalarAsync(ct));
        await Assert.ThrowsAsync<InvalidDataException>(() => painel.Avancar(id, ct));
        Assert.Equal(0L, await cmd.ExecuteScalarAsync(ct));

        var outra = Guid.NewGuid();
        await banco.Adicionar(outra, new(1, Guid.NewGuid(), 1, null), ct);
        await painel.Avancar(outra, ct);
        await banco.Adicionar(outra, new(2, Guid.NewGuid(), 1, Guid.NewGuid()), ct);
        await Assert.ThrowsAsync<InvalidDataException>(() => painel.Avancar(outra, ct));
        var anterior = await painel.Ler(outra, ct);
        Assert.Equal(1, anterior.Versao);
        Assert.Equal([2, 3, 4], anterior.Livres);
    }

    [Theory]
    [InlineData("projetar")]
    [InlineData("reconstruir")]
    public async Task SemManutencao(string rota)
    {
        await using var app = new Ensaio();
        await using var prod = app.WithWebHostBuilder(b => b.UseEnvironment("Production"));
        using var http = prod.CreateClient();
        var r = await http.PostAsync($"/sessoes/{id}/{rota}", null, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, r.StatusCode);
        var ct = TestContext.Current.CancellationToken;
        var url = $"/sessoes/{id}";
        using var venda = await http.PostAsJsonAsync(url + "/comandos",
            new Pedido(Guid.NewGuid(), 1, 0), ct);
        venda.EnsureSuccessStatusCode();
        using var espera = await http.GetAsync(url + "?minima=1", ct);
        Assert.Equal(HttpStatusCode.Conflict, espera.StatusCode);
        await using var fonte = Banco.Abrir("provas");
        var painel = new Projetor(fonte, new Banco(fonte));
        await painel.Avancar(id, ct);
        var mapa = await http.GetFromJsonAsync<Mapa>(url + "?minima=1", ct);
        Assert.NotNull(mapa);
        Assert.Equal(1, mapa.Versao);
        Assert.Equal([2, 3, 4], mapa.Livres);
    }
}
