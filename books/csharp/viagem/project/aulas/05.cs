using Estrada;
using Grpc.Core;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Server.Kestrel.Core;

static partial class Viagem
{
    sealed class Linha(bool negar) : Onibus.OnibusBase
    {
        public override async Task<Resposta> Reservar(Pedido pedido, ServerCallContext ctx)
        {
            ctx.CancellationToken.ThrowIfCancellationRequested();
            if (pedido.Viagem == "lotado")
                return new Resposta { Aceita = false, Motivo = "sem lugar" };
            await Iniciar("onibus", pedido.Viagem, negar ? "recusada" : "emitida");
            if (await Estado("onibus", pedido.Viagem) != "emitida")
                return new Resposta { Aceita = false, Motivo = "recusa anterior" };
            return new Resposta { Aceita = true, Motivo = "emitida" };
        }
    }

    static async Task<WebApplication> Terminal(bool negar = false)
    {
        var b = WebApplication.CreateSlimBuilder();
        b.Logging.ClearProviders();
        b.WebHost.ConfigureKestrel(k => k.Listen(IPAddress.Loopback, 0,
            opt => opt.Protocols = HttpProtocols.Http2));
        b.Services.AddGrpc();
        b.Services.AddSingleton(new Linha(negar));
        var app = b.Build();
        app.MapGrpcService<Linha>();
        await app.StartAsync();
        return app;
    }

    static async Task<Resposta> Pedir(string endereco, string id)
    {
        using var canal = GrpcChannel.ForAddress(endereco);
        var cliente = new Onibus.OnibusClient(canal);
        return await cliente.ReservarAsync(new Pedido { Viagem = id },
            deadline: DateTime.UtcNow.AddSeconds(4));
    }

    public static async Task Aula05(bool erro, string[] args)
    {
        await Preparar();
        await using var app = await Terminal();
        var destino = app.Urls.Single();
        var a = await Pedir(destino, "V7");
        var b = await Pedir(destino, "lotado");
        bool prometeu = erro || b.Aceita;
        Console.WriteLine($"primeira={a.Motivo} segunda={b.Motivo} prometeu={prometeu}");
        Exigir(a.Aceita && !prometeu && await Estado("onibus", "lotado") == "ausente",
               "recusa mal interpretada");
    }
}
