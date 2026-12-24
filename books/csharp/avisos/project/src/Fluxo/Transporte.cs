using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;

namespace Fluxo;

public sealed record Aviso(Guid Id, string Texto,
    [property: System.Text.Json.Serialization.JsonRequired] bool ComChave);

public static class Rede
{
    public static IServiceCollection AdicionarEnvio(this IServiceCollection servicos, Uri baseUri)
    {
        servicos.AddHttpClient("simples", c =>
        {
            c.BaseAddress = baseUri;
            c.Timeout = TimeSpan.FromSeconds(4);
        }).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
        servicos.AddHttpClient("seguro", c => c.BaseAddress = baseUri)
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false })
            .AddStandardResilienceHandler(o =>
            {
                o.AttemptTimeout.Timeout = TimeSpan.FromSeconds(1);
                o.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(4);
                o.Retry.MaxRetryAttempts = 2;
                o.Retry.Delay = TimeSpan.FromMilliseconds(50);
                o.Retry.UseJitter = true;
                o.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(10);
                o.CircuitBreaker.MinimumThroughput = 3;
                o.CircuitBreaker.FailureRatio = 1;
                o.CircuitBreaker.BreakDuration = TimeSpan.FromSeconds(5);
            });
        servicos.AddSingleton<Transporte>();
        return servicos;
    }
}

public sealed class Transporte(IHttpClientFactory fabrica)
{
    public async Task Enviar(Aviso aviso, CancellationToken ct)
    {
        using var http = fabrica.CreateClient(aviso.ComChave ? "seguro" : "simples");
        using var pedido = new HttpRequestMessage(HttpMethod.Post, $"envios/{aviso.Id}")
        {
            Content = JsonContent.Create(new { aviso.Texto })
        };
        if (aviso.ComChave)
            pedido.Headers.Add("Idempotency-Key", aviso.Id.ToString());
        using var resposta = await http.SendAsync(pedido, ct);
        resposta.EnsureSuccessStatusCode();
        if (resposta.StatusCode != System.Net.HttpStatusCode.OK)
            throw new HttpRequestException("Envio sem confirmação final.", null, resposta.StatusCode);
    }

    public async Task<Prova?> Consultar(Guid id, CancellationToken ct)
    {
        using var http = fabrica.CreateClient("simples");
        using var resposta = await http.GetAsync($"historico/{id}", ct);
        if (resposta.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
        resposta.EnsureSuccessStatusCode();
        if (resposta.StatusCode != System.Net.HttpStatusCode.OK) return null;
        var opcoes = new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web)
        {
            AllowDuplicateProperties = false
        };
        return await resposta.Content.ReadFromJsonAsync<Prova>(opcoes, ct)
            ?? throw new System.Text.Json.JsonException("Histórico vazio.");
    }
}

public sealed record Prova(string Texto,
    [property: System.Text.Json.Serialization.JsonRequired] bool ComChave,
    int Tentativas, int Efeitos);
