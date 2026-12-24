using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Fluxo;

namespace Central;

public static class Comandos
{
    public static async Task<int> Main(string[] args)
    {
        using var fim = new CancellationTokenSource();
        Console.CancelKeyPress += (_, e) => { e.Cancel = true; fim.Cancel(); };
        try { return await Rodar(args, fim.Token); }
        catch (OperationCanceledException) when (fim.IsCancellationRequested) { return 130; }
    }

    private static async Task<int> Rodar(string[] args, CancellationToken ct)
    {
        if (args is ["volatil", "cair" or "ler"])
        {
            var caixa = new Caixa(1);
            if (args[1] == "cair")
            {
                var entrou = caixa.Tentar(new Aviso(Guid.NewGuid(), "Exame pronto", true));
                Console.WriteLine($"aceito={entrou}");
                Environment.Exit(91);
            }
            caixa.Fechar();
            int quantidade = 0;
            await foreach (var aviso in caixa.Ler(ct)) quantidade++;
            Console.WriteLine($"restantes={quantidade}");
            return 0;
        }
        if (args is ["volatil", ..]) return 2;
        var arquivo = Environment.GetEnvironmentVariable("ArquivoAvisos")
            ?? Path.Combine(Path.GetTempPath(), "avisos.db");
        var banco = new Banco(arquivo).Preparar();
        if (args is ["novo", var id, "com" or "sem", var texto] && Guid.TryParse(id, out var codigo))
        {
            var novo = banco.Registrar(new Aviso(codigo, texto, args[2] == "com"));
            Console.WriteLine(novo ? "registrado" : "repetido");
            return 0;
        }
        if (args is ["pendente"])
        {
            Console.WriteLine(banco.Proximo()?.Id.ToString() ?? "vazio");
            return 0;
        }
        void Cortar(string ponto)
        {
            if (args.Length == 2 && args[1] == ponto) Environment.Exit(92);
        }
        if (args is ["publicar"] or ["publicar", "antes" or "depois"])
        {
            await using var fila = await Fila.Conectar("avisos", ct);
            var fez = await new Publicador(banco, fila).Passo(ct, Cortar);
            Console.WriteLine(fez ? "publicado" : "vazio");
            return 0;
        }
        var endereco = Environment.GetEnvironmentVariable("Provedor") ?? "http://localhost:5580/";
        if (args is ["turno"])
        {
            var builder = Host.CreateApplicationBuilder();
            builder.Services.AddSingleton(banco);
            builder.Services.AdicionarEnvio(new Uri(endereco));
            builder.Services.AddSingleton<Sinais>();
            builder.Services.AddHostedService<Turno>();
            await builder.Build().RunAsync(ct);
            return 0;
        }
        using var servicos = new ServiceCollection().AdicionarEnvio(new Uri(endereco)).BuildServiceProvider();
        var transporte = servicos.GetRequiredService<Transporte>();
        if (args is ["consumir"] or ["consumir", "aceito" or "gravado"])
        {
            await using var fila = await Fila.Conectar("avisos", ct);
            var acao = await new Consumidor(banco, fila, transporte).Passo(ct, Cortar);
            Console.WriteLine(acao);
            return 0;
        }
        if (args is ["estado", var valor] && Guid.TryParse(valor, out var chave))
        {
            Console.WriteLine(banco.Consultar(chave)?.Estado ?? "ausente");
            return 0;
        }
        if (args is ["conciliar", var busca] && Guid.TryParse(busca, out var operacao))
        {
            Console.WriteLine(await new Conciliar(banco, transporte).Executar(operacao, ct));
            return 0;
        }
        if (args is ["repor", var alvo] && Guid.TryParse(alvo, out var esperado))
        {
            await using var fila = await Fila.Conectar("avisos", ct);
            Console.WriteLine(await new Triagem(fila).Reprocessar(esperado, ct));
            return 0;
        }
        return 2;
    }
}
