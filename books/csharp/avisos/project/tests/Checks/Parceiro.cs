using System.Net.Http.Json;
using Fluxo;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

public sealed class Parceiro : IDisposable
{
    private readonly WebApplicationFactory<Program> host = new();
    private readonly ServiceProvider servicos;
    public Transporte Transporte => servicos.GetRequiredService<Transporte>();

    public Parceiro()
    {
        var rede = new ServiceCollection().AdicionarEnvio(new Uri("http://local/"));
        foreach (var nome in new[] { "simples", "seguro" })
            rede.AddHttpClient(nome).ConfigurePrimaryHttpMessageHandler(() => host.Server.CreateHandler());
        servicos = rede.BuildServiceProvider();
    }

    public async Task<Historico> Conferir(Guid id, CancellationToken ct)
    {
        using var http = host.CreateClient();
        return (await http.GetFromJsonAsync<Historico>($"/historico/{id}", ct))!;
    }

    public void Dispose()
    {
        servicos.Dispose();
        host.Dispose();
    }
}
