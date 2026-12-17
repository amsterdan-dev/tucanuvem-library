using Microsoft.AspNetCore.Hosting;
using System.Net;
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
        Assert.Equal(f, Assert.Single(await banco.Listar(id, ct)));
    }

    [Fact]
    public async Task DesfazPrimeiraLinha()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fonte = Banco.Abrir("provas");
        var banco = new Banco(fonte);
        var painel = new Projetor(fonte, banco);
        await banco.Adicionar(id, new(1, Guid.NewGuid(), 1, null), ct);
        await banco.Adicionar(id, new(2, Guid.NewGuid(), 1, Guid.NewGuid()), ct);
        await Assert.ThrowsAsync<InvalidDataException>(() => painel.Avancar(id, ct, refazer: true));
        await using var cmd = fonte.CreateCommand("SELECT count(*) FROM mapas WHERE sessao=$1");
        cmd.Parameters.AddWithValue(id);
        Assert.Equal(0L, await cmd.ExecuteScalarAsync(ct));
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
    }
}
