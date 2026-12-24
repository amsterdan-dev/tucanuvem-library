using Estrada;
using Grpc.Core;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Server.Kestrel.Core;

static partial class Viagem
{
    sealed class Linha(bool negar, bool interromper) : Onibus.OnibusBase
    {
        public override async Task<Resposta> Reservar(Pedido pedido, ServerCallContext ctx)
        {
            ctx.CancellationToken.ThrowIfCancellationRequested();
            if (pedido.Viagem == "lotado")
                return new Resposta { Aceita = false, Motivo = "sem lugar" };
            bool gravou = await Iniciar("onibus", pedido.Viagem, negar ? "recusada" : "emitida");
            if (gravou && interromper)
                throw new RpcException(new Status(StatusCode.Unavailable, "sem resposta de negócio"));
            if (await Estado("onibus", pedido.Viagem) != "emitida")
                return new Resposta { Aceita = false, Motivo = "recusa anterior" };
            return new Resposta { Aceita = true, Motivo = "emitida" };
        }
    }

    static async Task<WebApplication> Terminal(bool negar = false, bool interromper = false)
    {
        var b = WebApplication.CreateSlimBuilder();
        b.Logging.ClearProviders();
        b.WebHost.ConfigureKestrel(k => k.Listen(IPAddress.Loopback, 0,
            opt => opt.Protocols = HttpProtocols.Http2));
        b.Services.AddGrpc();
        b.Services.AddSingleton(new Linha(negar, interromper));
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
        await using var outra = await Terminal(true);
        var repetida = await Pedir(outra.Urls.Single(), "V7");
        var recusada = await Pedir(outra.Urls.Single(), "V8");
        var deNovo = await Pedir(destino, "V8");
        if (!repetida.Aceita || recusada.Aceita || deNovo.Aceita ||
            await Estado("onibus", "V7") != "emitida" || await Estado("onibus", "V8") != "recusada")
            throw new Exception("a decisão mudou");
        if (!a.Aceita || b.Aceita || a.Motivo != "emitida" || b.Motivo != "sem lugar" ||
            await Estado("onibus","lotado") != "ausente")
            throw new Exception("controle da resposta do transporte");
        bool prometeu = erro || b.Aceita;
        Console.WriteLine($"primeira={a.Motivo} segunda={b.Motivo} prometeu={prometeu}");
        Exigir(!prometeu,
               "recusa mal interpretada");
    }
}
