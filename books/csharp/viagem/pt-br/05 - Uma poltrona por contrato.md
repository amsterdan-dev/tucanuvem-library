# 5. Uma poltrona por contrato

A viação atende centenas de agências. Cada uma descreve uma viagem de um jeito. Uma manda o número em uma frase, outra manda três campos, uma terceira espera que a palavra “recebido” signifique “emitido”. O primeiro pedido da viação foi bem simples. “Podemos combinar com antecedência o que cada lado envia?”

Um contrato ajuda inclusive quando as duas equipes usam C#. A viação pode publicar uma descrição e a agência pode gerar o código que conversa com ela. Vamos usar gRPC, um mecanismo de chamada remota, com mensagens descritas em Protocol Buffers.

## Leia o acordo como se fosse a outra equipe

Abra `passagem.proto`. A operação recebe um pedido e entrega uma resposta. A palavra `returns` indica o tipo esperado. Os números dos campos identificam cada valor na representação transmitida. Ao retirar um campo, reserve seu número para evitar que uma versão antiga leia um valor novo com significado errado.

```proto
syntax = "proto3";
option csharp_namespace = "Estrada";
package estrada.v1;
service Onibus {
  rpc Reservar (Pedido) returns (Resposta);
}
message Pedido { string viagem = 1; }
message Resposta { bool aceita = 1; string motivo = 2; }
```

Encontre `Protobuf` em `Viagem.csproj`. `Both` pede a geração dos dois lados durante a compilação. A agência usa `OnibusClient`. A viação fornece a implementação de `OnibusBase`. Só o contrato e nossa implementação estão no pacote de estudo. O SDK gera as demais classes no diretório temporário.

## Diferencie duas respostas negativas

Na entrada especial `lotado` o servidor responde normalmente e a mensagem contém uma recusa. Quando o servidor está fora do ar, a agência pode terminar sem nenhuma resposta comercial. Essa diferença vai decidir se devemos estornar um pagamento ou investigar um resultado incerto.

Em `aulas/05.cs` configure uma porta local dedicada ao HTTP/2. O [roteiro do ASP.NET Core para gRPC](https://learn.microsoft.com/en-us/aspnet/core/grpc/aspnetcore?view=aspnetcore-10.0) mostra o registro de serviços. A [configuração sem TLS](https://learn.microsoft.com/en-us/aspnet/core/grpc/troubleshoot?view=aspnetcore-10.0) fica aqui limitada à interface de loopback da bancada. Use conexões protegidas e autenticação adequada fora do exercício.

```csharp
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
```

```bash
docker compose run --rm -T dev bash montar 05 aula
docker compose run --rm -T dev bash montar 05 erro

./m aula 05
./m erro 05
docker compose run --rm -T dev bash validar 05
```

Espere `primeira=emitida segunda=sem lugar prometeu=False`. A contraprova interpreta uma resposta de transporte bem-sucedida como autorização para embarcar. O registro de emissão continua ausente. Confira também o comportamento dos pedidos normais quando `negar` vale verdadeiro. O serviço grava a primeira decisão para a viagem e a consulta antes de responder. Uma repetição posterior precisa respeitar a recusa anterior.

## Duas respostas que sobrevivem à troca de turno

E se a nova atendente não tiver lugares para vender? Para a mesma viagem V7, vale a passagem que já saiu. Abrimos uma segunda instância que recusa novos pedidos e perguntamos por V7. Em seguida ela recusa V8. Ao repetir V8 no primeiro servidor, a recusa também deve permanecer. Os dois servidores consultam a decisão gravada pela viação.

O parâmetro `interromper` prepara uma experiência da última aula. Ele só age quando acaba de entrar um registro. Assim conseguimos provocar uma falha de comunicação depois da decisão, sem perder a decisão em si.

## Dê um prazo ao pedido

`deadline` marca até quando o cliente espera. A [documentação de prazos e cancelamento](https://learn.microsoft.com/en-us/aspnet/core/grpc/deadlines-cancellation?view=aspnetcore-10.0) explica como levar o limite a chamadas dependentes. O servidor consulta o sinal antes de começar. Cancelar a espera depois de uma gravação não a desfaz. Um serviço longo precisa propagar o sinal também às operações que admitem cancelamento.

O cliente cria e descarta um canal a cada chamada de `Pedir` para simplificar o encerramento. Em uma aplicação que faz muitas chamadas, reutilize os canais compatíveis com o destino e a configuração. Uma assinatura tipada não elimina conexões, atrasos ou mudanças de versão.

Uma transportadora aceita o pedido de cotação mas devolve `aceita=false` para carga acima do limite. Repetir imediatamente ajudaria? A carga continua pesada. Um prazo esgotado pede outra investigação. Primeiro descubra se o serviço decidiu algo antes de perder o contato.

---

[O comprovante que se perdeu no caminho](04%20-%20O%20comprovante%20que%20se%20perdeu%20no%20caminho.md) · [Sumário](Sum%C3%A1rio.md) · [O endereço que o passageiro conhece](06%20-%20O%20endere%C3%A7o%20que%20o%20passageiro%20conhece.md)
