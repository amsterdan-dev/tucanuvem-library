# 11. Uma mensagem que sempre falha

Uma atualização do produtor começou a enviar eventos da versão 2. A central só entende a versão 1. Fechar o canal devolve o mesmo corpo ao broker. Quantas vezes deveríamos repetir a leitura para aprender a interpretar a nova versão?

## Separe compatibilidade de disponibilidade

Defina os limites da versão 1. Admitiremos campos adicionais. ID válido, texto preenchido e a presença explícita de `ComChave` serão obrigatórios. Em C#, um booleano ausente pode assumir `false`. Aqui isso mudaria a decisão sobre repetir o envio. Use `JsonRequired` para exigir o campo, inclusive quando o valor legítimo é falso.

**Em `src/Fluxo/Transporte.cs`, substitua**

```csharp
namespace Fluxo;

public sealed record Aviso(Guid Id, string Texto, bool ComChave);

public static class Rede
```

**Por**

```csharp
namespace Fluxo;

public sealed record Aviso(Guid Id, string Texto,
    [property: System.Text.Json.Serialization.JsonRequired] bool ComChave);

public static class Rede
```

**Arquivo `src/Fluxo/Contrato.cs`**

```csharp
using System.Text.Json;

namespace Fluxo;

public static class Contrato
{
    private static readonly JsonSerializerOptions Opcoes = new() { AllowDuplicateProperties = false };

    public static Aviso Ler(string corpo)
    {
        var evento = JsonSerializer.Deserialize<Evento>(corpo, Opcoes);
        if (evento is not { Versao: 1, Aviso: { } a } ||
            a.Id == Guid.Empty || string.IsNullOrWhiteSpace(a.Texto))
            throw new JsonException("Evento incompatível.");
        return a;
    }
}

public sealed class Triagem(Fila fila)
{
    public async Task<string> Reprocessar(Guid esperado, CancellationToken ct)
    {
        var item = await fila.Obter(fila.Erros, ct);
        if (item is null) return "vazio";
        var aviso = Contrato.Ler(item.Corpo);
        if (aviso.Id != esperado || !aviso.ComChave) throw new InvalidOperationException("Revisar lote.");
        await fila.Publicar(fila.Nome, item.Corpo, ct);
        await fila.Confirmar(item, ct);
        return "reposto";
    }
}
```

O leitor recusa repetições de campos que conhece, como `ComChave`, e versões desconhecidas. Na versão 1 ignora campos extras, como `Cor`, mesmo se aparecerem duas vezes. Esse campo não participa da decisão. Para evoluir para v2, publique primeiro um consumidor capaz de ler ambos os formatos, migre os produtores e monitore os v1 pendentes antes de remover o suporte antigo. Prefira amostras reais anonimizadas de cada versão nos testes de compatibilidade.

## Dê um destino ao corpo recusado

Usaremos a segunda fila durável declarada no capítulo 7, com o sufixo `.erros`. A aplicação republica o corpo, aguarda a confirmação e só então confirma a entrega original. Uma queda nesse intervalo pode deixar duas cópias para análise. O mecanismo difere do [dead lettering do broker](https://www.rabbitmq.com/docs/dlx), no qual o RabbitMQ encaminha mensagens segundo suas regras.

**Em `src/Fluxo/Consumidor.cs`, substitua**

```csharp
using System.Text.Json;

namespace Fluxo;
```

**Por**

```csharp
using System.Text.Json;
using Polly;

namespace Fluxo;
```

**Em `src/Fluxo/Consumidor.cs`, substitua**

```csharp
        var entrega = await fila.Obter(fila.Nome, ct);
        if (entrega is null) return "vazio";
        var aviso = JsonSerializer.Deserialize<Evento>(entrega.Corpo)!.Aviso;
        var acao = banco.Reservar(aviso);
        if (acao == "enviar")
        {
            await transporte.Enviar(aviso, ct);
            marco?.Invoke("aceito");
            banco.Concluir(aviso.Id);
```

**Por**

```csharp
        var entrega = await fila.Obter(fila.Nome, ct);
        if (entrega is null) return "vazio";
        Aviso aviso;
        string acao;
        try
        {
            aviso = Contrato.Ler(entrega.Corpo);
            acao = banco.Reservar(aviso);
        }
        catch (Exception e) when (e is JsonException or IdentidadeDivergente)
        {
            return await Separar(entrega, ct);
        }

        if (acao == "enviar")
        {
            try { await transporte.Enviar(aviso, ct); }
            catch (Exception e) when (!ct.IsCancellationRequested &&
                e is HttpRequestException or ExecutionRejectedException or OperationCanceledException)
            {
                if (aviso.ComChave) return await Separar(entrega, ct);
                await fila.Confirmar(entrega, ct);
                return "incerto";
            }
            marco?.Invoke("aceito");
            banco.Concluir(aviso.Id);
```

**Em `src/Fluxo/Consumidor.cs`, substitua**

```csharp
        return acao;
    }
}
```

**Por**

```csharp
        return acao;
    }

    private async Task<string> Separar(Entrega entrega, CancellationToken ct)
    {
        await fila.Publicar(fila.Erros, entrega.Corpo, ct);
        await fila.Confirmar(entrega, ct);
        return "separado";
    }
}
```

Um JSON incompatível ou um ID divergente vai para análise. Quando o transporte falha após as tentativas permitidas, um envio com chave também vai para essa fila. Sem proteção, preserve a decisão `incerto`. Cancelamento do turno deve atravessar a rotina. Uma falha para publicar em `.erros` também se propaga, preservando a original sem ACK.

## Reponha sob supervisão

O operador deve investigar o motivo, corrigir o problema e verificar a validade da chave no fornecedor. `repor` considera apenas o primeiro corpo disponível. Exige o ID esperado, contrato compatível e uso de chave. Um item inválido ou diferente deixa o comando falhar. Ao fechar o canal sem confirmar, o broker pode devolvê-lo. Essa restrição deliberada impede procurar um ID consumindo silenciosamente os outros itens.

**Em `src/Central/Comandos.cs`, substitua**

```csharp
            return 0;
        }
        return 2;
    }
```

**Por**

```csharp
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
```

Uma fila vazia também devolveria zero mensagens se a proteção estivesse quebrada. Para provar a recusa, coloque primeiro uma mensagem real na fila de erros da bancada. Faça duas perguntas separadas.

| O identificador confere? | O envio tem chave? | Decisão |
| --- | --- | --- |
| Sim | Não | Recusar. O fornecedor pode repetir o efeito. |
| Não | Sim | Recusar. Esse aviso pertence a outra investigação. |

Em cada tentativa, feche o canal sem confirmar a mensagem recusada. Reabra a fila e procure o corpo original. Em seguida, confirme essa leitura para limpar o ensaio. A fila de trabalho precisa ter ficado vazia. O teste que encontra `vazio` sem mensagem continua útil para outra pergunta, a de saber se havia algo a examinar.

O produtor da fila pode ser outro serviço. As opções de JSON do provedor HTTP não acompanham os bytes publicados. Na última entrada de `SeparaSemPerderCorpo`, um aviso válido declara `ComChave` duas vezes com valores opostos. Qual é a autorização para repetir o envio? Sem uma resposta única, a triagem deve guardar o texto original, sem reservar o identificador no banco. Desserializar e gravar de novo apagaria a evidência.

Na cópia de treino, mude apenas [`AllowDuplicateProperties`](https://learn.microsoft.com/en-us/dotnet/api/system.text.json.jsonserializeroptions.allowduplicateproperties?view=net-10.0) para `true` em `Contrato.cs` depois de criar o teste. Rode `./m only TriagemTests` e procure `enviado` no lugar de `separado`. Restaure `false` e compare com `CampoNovoNaoMudaOContrato`. Aceitar um campo opcional desconhecido preserva a decisão sobre a chave. Aceitar duas respostas para a mesma pergunta muda essa decisão.

**Arquivo `tests/Checks/TriagemTests.cs`**

```csharp
using System.Net;
using System.Text.Json;
using Fluxo;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public class TriagemTests
{
    [Theory]
    [InlineData("invalido")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("{\"Versao\":2}")]
    [InlineData("""{"Versao":1,"Aviso":{"Id":"782102c3-f493-41eb-a047-37101f76b799","Texto":"Oi","ComChave":false,"ComChave":true}}""")]
    public async Task SeparaSemPerderCorpo(string corpo)
    {
        var ct = TestContext.Current.CancellationToken;
        using var lab = new Laboratorio();
        using var remoto = new Parceiro();
        await using var mq = await Corretor.Criar(ct);
        var fila = mq.Fila;
        await fila.Publicar(fila.Nome, corpo, ct);
        var consumidor = new Consumidor(lab.Banco, fila, remoto.Transporte);
        Assert.Equal("separado", await consumidor.Passo(ct));
        Assert.Equal("vazio", await consumidor.Passo(ct));
        var erro = await fila.Obter(fila.Erros, ct);
        Assert.Equal(corpo, erro!.Corpo);
        Assert.Null(lab.Banco.Consultar(Guid.Parse("782102c3-f493-41eb-a047-37101f76b799")));
        await fila.Confirmar(erro, ct);
    }

    [Fact]
    public void CampoNovoNaoMudaOContrato()
    {
        var a = new Aviso(Guid.NewGuid(), "Oi", true);
        var corpo = JsonSerializer.Serialize(new { Versao = 1, Aviso = a, Cor = "azul" });
        Assert.Equal(a, Contrato.Ler(corpo));
        Assert.Throws<JsonException>(() => Contrato.Ler(JsonSerializer.Serialize(new Evento(2, a))));
        var incompleto = new { Versao = 1, Aviso = new { a.Id, a.Texto } };
        Assert.Throws<JsonException>(() => Contrato.Ler(JsonSerializer.Serialize(incompleto)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RecusaMantemOCorpoNaFilaDeErros(bool chave)
    {
        var ct = TestContext.Current.CancellationToken;
        await using var mq = await Corretor.Criar(ct);
        var a = new Aviso(Guid.NewGuid(), "Consulta às nove", chave);
        var corpo = JsonSerializer.Serialize(new Evento(1, a));
        await mq.Fila.Publicar(mq.Fila.Erros, corpo, ct);
        var esperado = chave ? Guid.NewGuid() : a.Id;
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            new Triagem(mq.Fila).Reprocessar(esperado, ct));
        await mq.Reabrir(ct);
        Assert.Null(await mq.Fila.Obter(mq.Fila.Nome, ct));
        var preservada = await mq.Esperar(ct, mq.Fila.Erros);
        Assert.Equal(corpo, preservada.Corpo);
        await mq.Fila.Confirmar(preservada, ct);
    }

    private sealed class Falha : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req, CancellationToken ct) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ReporSoQuandoSeguro(bool chave)
    {
        var ct = TestContext.Current.CancellationToken;
        using var lab = new Laboratorio();
        using var remoto = new Parceiro();
        await using var mq = await Corretor.Criar(ct);
        var fila = mq.Fila;
        var a = lab.Novo(chave);
        lab.Banco.Registrar(a);
        await new Publicador(lab.Banco, fila).Passo(ct);
        var rede = new ServiceCollection().AdicionarEnvio(new Uri("http://local/"));
        rede.AddHttpClient(chave ? "seguro" : "simples").ConfigurePrimaryHttpMessageHandler(() => new Falha());
        using var servicos = rede.BuildServiceProvider();
        var ruim = new Consumidor(lab.Banco, fila, servicos.GetRequiredService<Transporte>());
        Assert.Equal(chave ? "separado" : "incerto", await ruim.Passo(ct));

        var triagem = new Triagem(fila);
        Assert.Equal(chave ? "reposto" : "vazio", await triagem.Reprocessar(a.Id, ct));
        var volta = new Consumidor(lab.Banco, fila, remoto.Transporte);
        Assert.Equal(chave ? "enviado" : "vazio", await volta.Passo(ct));
        if (chave) Assert.Equal(1, (await remoto.Conferir(a.Id, ct)).Efeitos);

        await mq.Reabrir(ct);
        Assert.Null(await mq.Fila.Obter(mq.Fila.Nome, ct));
        Assert.Null(await mq.Fila.Obter(mq.Fila.Erros, ct));
    }
}
```

```bash
# Máquina B
./m only TriagemTests
./m test
./m central repor 10000000-0000-0000-0000-000000000002
```

Espere 61 testes. Na bancada das aulas, o último comando encontra `vazio`. O caso `ReporSoQuandoSeguro` exercita a reposição com um provedor que devolve 503, seguido da troca por um saudável. As filas desse caso são exclusivas do teste. Só a variante com chave chega à nova chamada.

Por que consultar as duas filas **depois** de reabrir a conexão? Uma entrega pode estar com o consumidor e ainda não ter sido confirmada. O canal antigo não a oferece de novo nessa leitura. Na cópia de treino, retire só o ACK no fim de `Separar` e rode `./m only TriagemTests`. A mensagem reaparece na fila principal. Restaure, retire só o ACK em `Reprocessar` e repita. Desta vez a fila de erros volta a ter uma entrega. Restaure o segundo ACK e confira que as duas filas ficam vazias.

**Limite da bancada.** Os produtores deste projeto enviam texto UTF-8 válido. A fila converte bytes em texto antes da triagem. Uma sequência inválida pode virar um caractere de substituição e ainda formar um JSON legível. A comparação acima comprova a preservação do texto recebido por esses produtores. Se o contrato exigir conservar qualquer sequência de bytes, preserve o corpo original antes de decodificar, recuse UTF-8 inválido e encaminhe os bytes originais para investigação.

## Recupere um aviso pela linha de comando

Com o provedor de A ativo, vamos apontar **um único processo** da central para uma porta fechada em `dev`. O comando `env` altera o destino só durante essa execução. No comando seguinte o endereço habitual já estará de volta. Use fila vazia e este ID novo.

```bash
# Máquina B
id=10000000-0000-0000-0000-000000000004
./m central novo "$id" com "Novo horário"
./m central publicar
docker compose exec dev env Provedor=http://127.0.0.1:1/ dotnet run --project src/Central -- consumir
./m central estado "$id"
./m central repor "$id"
./m central consumir
./m central estado "$id"
```

Espere `separado` ao esgotar as tentativas, depois `enviando` na reserva. A falha foi provocada pela configuração temporária e a chave continua válida. A reposição devolve `reposto`. A nova entrega chega ao servidor de A e produz `enviado`, seguido de `concluido` na consulta. Se a reserva já estava concluída antes do ensaio, escolha um ID inédito.

**Desafio.** Um erro 400 também pode acabar separado. O ID confere e há uma chave. Você executaria `repor` imediatamente?

**Resposta comentada.** A chave reduz o risco de duplicar o efeito. O mesmo pedido inválido tende a falhar de novo. Investigue a incompatibilidade e combine a correção com o fornecedor. O piloto conserva o corpo em texto UTF-8, sem classificar todos os erros nem auditar o operador. Antes de liberar uma ferramenta de reposição, restrinja o acesso, registre o motivo e defina um limite de tentativas.

**A seguir** · [12. Um turno inteiro sem apertar Enter](12%20-%20Um%20turno%20inteiro%20sem%20apertar%20Enter.md)
