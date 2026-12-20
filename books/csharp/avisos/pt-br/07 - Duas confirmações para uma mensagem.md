# 7. Duas confirmações para uma mensagem

Nina põe o pedido na bandeja de saída. Uma colega assina que recebeu o papel e deixa o turno seguinte cuidar do envio. Qual das duas pode dizer que o papel chegou à bandeja? E quem pode garantir que a empresa já aceitou o envio?

A central vai entregar o pedido ao programa que mantém a fila, o RabbitMQ. Chamamos quem coloca o pedido na fila de **publicador** e quem o retira para trabalhar de **consumidor**. Um pode terminar seu turno antes que o outro comece.

O broker recebeu a publicação. Para provar processamento, precisamos de outra evidência. Vamos separar as duas [confirmações do RabbitMQ](https://www.rabbitmq.com/docs/confirms) usando um broker real no Docker.

![O publicador recebe uma confirmação da fila. O consumidor faz o trabalho e envia à fila uma confirmação separada.](imagens/confirmacoes.png)

## Um endereço que só existe na bancada

O nome `broker` identifica o serviço na rede do Compose. Não publicamos a porta AMQP no computador. O nome do host é estável para o nó encontrar seus dados ao reiniciar. O volume `mensagens` guarda o estado do RabbitMQ. O volume `perfil` continua com os pacotes e o banco do aluno.

**Em `compose.yaml`, substitua**

```yaml
    environment:
      ASPNETCORE_ENVIRONMENT: Development
      ArquivoAvisos: /state/student/avisos.db
    volumes:
```

**Por**

```yaml
    environment:
      ASPNETCORE_ENVIRONMENT: Development
      FILA_CHAVE: ${FILA_CHAVE:-}
      ArquivoAvisos: /state/student/avisos.db
    volumes:
```

**Em `compose.yaml`, substitua**

```yaml
    ports:
      - "127.0.0.1:${AVISOS_PORT:-5580}:5580"
volumes:
  perfil:
```

**Por**

```yaml
    ports:
      - "127.0.0.1:${AVISOS_PORT:-5580}:5580"
    depends_on:
      broker:
        condition: service_healthy
  broker:
    image: rabbitmq:4.4.2-alpine
    hostname: broker
    environment:
      RABBITMQ_DEFAULT_USER: aluno
      RABBITMQ_DEFAULT_PASS: ${FILA_CHAVE:-}
    healthcheck:
      test: ["CMD", "rabbitmq-diagnostics", "-q", "check_port_connectivity"]
      interval: 5s
      timeout: 8s
      retries: 20
    volumes:
      - mensagens:/var/lib/rabbitmq
volumes:
  mensagens:
  perfil:
```

O primeiro acesso usa uma credencial aleatória de laboratório. Gere-a só se ainda não houver uma no `.env`. A imagem do SDK lê um UUID do Linux sem acesso à rede. Proteja esse arquivo e mantenha-o enquanto usar o volume. Mudar o valor no arquivo não redefine a senha de um usuário já criado no broker.

```bash
# Máquina
if ! grep -q '^FILA_CHAVE=.' .env; then
    chave=$(docker run --rm --network none mcr.microsoft.com/dotnet/sdk:10.0.405 cat /proc/sys/kernel/random/uuid)
    printf 'FILA_CHAVE=%s\n' "$chave" >> .env
fi
docker compose up -d --build --wait
docker compose exec broker rabbitmq-diagnostics -q ping
```

O `healthcheck` dá tempo para abrir as portas. O ping verifica o nó. Só uma operação AMQP confirmará que a central consegue entrar. Automatize a preparação para as próximas bancadas.

**Em `m`, substitua**

```bash
        if [ ! -f .env ]; then
            (set -C; printf 'DEV_UID=%s\nDEV_GID=%s\n' "$(id -u)" "$(id -g)" > .env)
        fi
        docker compose up -d --build --wait ;;
```

**Por**

```bash
        if [ ! -f .env ]; then
            (set -C; printf 'DEV_UID=%s\nDEV_GID=%s\n' "$(id -u)" "$(id -g)" > .env)
        fi
        if ! grep -q '^FILA_CHAVE=.' .env; then
            chave=$(docker run --rm --network none mcr.microsoft.com/dotnet/sdk:10.0.405 cat /proc/sys/kernel/random/uuid)
            printf 'FILA_CHAVE=%s\n' "$chave" >> .env
        fi
        docker compose up -d --build --wait ;;
```

## Acompanhe os dois sentidos

Acrescente o [cliente .NET do RabbitMQ](https://www.rabbitmq.com/client-libraries/dotnet-api-guide). Uma conexão transporta canais. Usaremos um canal por sessão, com operações em sequência. A recuperação automática está desligada para que cada queda nos obrigue a escolher como retomar.

**Em `src/Fluxo/Fluxo.csproj`, substitua**

```xml
    <PackageReference Include="Microsoft.Extensions.Http.Resilience" Version="10.11.1" />
    <PackageReference Include="Microsoft.Data.Sqlite" Version="10.0.16" />
  </ItemGroup>
</Project>
```

**Por**

```xml
    <PackageReference Include="Microsoft.Extensions.Http.Resilience" Version="10.11.1" />
    <PackageReference Include="Microsoft.Data.Sqlite" Version="10.0.16" />
    <PackageReference Include="RabbitMQ.Client" Version="7.3.1" />
  </ItemGroup>
</Project>
```

**Arquivo `src/Fluxo/Fila.cs`**

```csharp
using RabbitMQ.Client;
using System.Text;

namespace Fluxo;

public sealed class Fila : IAsyncDisposable
{
    private readonly IConnection conexao;
    private readonly IChannel canal;
    public string Nome { get; }
    public string Erros => Nome + ".erros";

    private Fila(IConnection conexao, IChannel canal, string nome)
    {
        this.conexao = conexao;
        this.canal = canal;
        Nome = nome;
    }

    public static async Task<Fila> Conectar(string nome, CancellationToken ct)
    {
        var fabrica = new ConnectionFactory
        {
            HostName = "broker",
            UserName = "aluno",
            Password = Environment.GetEnvironmentVariable("FILA_CHAVE")
                ?? throw new InvalidOperationException("Prepare a bancada."),
            AutomaticRecoveryEnabled = false
        };
        var conexao = await fabrica.CreateConnectionAsync(ct);
        try
        {
            var opcoes = new CreateChannelOptions(true, true);
            var canal = await conexao.CreateChannelAsync(opcoes, ct);
            var fila = new Fila(conexao, canal, nome);
            foreach (var alvo in new[] { fila.Nome, fila.Erros })
                await canal.QueueDeclareAsync(alvo, durable: true, exclusive: false,
                    autoDelete: false, arguments: new Dictionary<string, object?> { ["x-queue-type"] = "classic" },
                    cancellationToken: ct);
            return fila;
        }
        catch
        {
            await conexao.DisposeAsync();
            throw;
        }
    }

    public async Task Publicar(string destino, string corpo, CancellationToken ct)
    {
        var props = new BasicProperties { Persistent = true, ContentType = "application/json" };
        await canal.BasicPublishAsync("", destino, mandatory: true, basicProperties: props,
            body: Encoding.UTF8.GetBytes(corpo), cancellationToken: ct);
    }

    public async Task<Entrega?> Obter(string origem, CancellationToken ct)
    {
        var item = await canal.BasicGetAsync(origem, autoAck: false, cancellationToken: ct);
        return item is null ? null : new Entrega(item.DeliveryTag,
            Encoding.UTF8.GetString(item.Body.Span), item.Redelivered);
    }

    public async Task Confirmar(Entrega entrega, CancellationToken ct) =>
        await canal.BasicAckAsync(entrega.Tag, multiple: false, cancellationToken: ct);

    public async Task ExcluirTeste(CancellationToken ct)
    {
        if (!Nome.StartsWith("teste-", StringComparison.Ordinal)) throw new InvalidOperationException();
        await canal.QueueDeleteAsync(Nome, cancellationToken: ct);
        await canal.QueueDeleteAsync(Erros, cancellationToken: ct);
    }

    public async ValueTask DisposeAsync()
    {
        try { await canal.DisposeAsync(); }
        finally { await conexao.DisposeAsync(); }
    }
}

public sealed record Entrega(ulong Tag, string Corpo, bool Reentregue);
```

Leia o caminho de ida. Declaramos duas filas clássicas duráveis, uma para trabalho e outra reservada para erros no capítulo 11. Pedimos persistência da mensagem. Publicamos na exchange padrão, usando o nome da fila como chave de roteamento. Os dois valores `true` em `CreateChannelOptions` ligam as confirmações de publicação e seu rastreamento. Com `mandatory`, uma mensagem sem destino pode ser devolvida. Aguarde `BasicPublishAsync` e trate a falha antes de considerar a saída publicada.

Na volta, `BasicGetAsync` consulta uma mensagem por vez. `autoAck: false` dá ao consumidor a oportunidade de terminar o trabalho. A confirmação usa o número da entrega no mesmo canal. Esse número só vale ali. É o ID dentro do evento que atravessa reconexões.

## Feche o canal cedo demais

Cada teste cria uma fila com nome único. O auxiliar repete a consulta por tempo limitado quando precisa aguardar uma reentrega. A proteção em `ExcluirTeste` evita remover a fila de estudo por engano.

**Arquivo `tests/Checks/Corretor.cs`**

```csharp
using Fluxo;

public sealed class Corretor : IAsyncDisposable
{
    public Fila Fila { get; private set; }
    private Corretor(Fila fila) => Fila = fila;

    public static async Task<Corretor> Criar(CancellationToken ct) =>
        new(await Fila.Conectar($"teste-{Guid.NewGuid():N}", ct));

    public async Task Reabrir(CancellationToken ct)
    {
        var nome = Fila.Nome;
        await Fila.DisposeAsync();
        Fila = await Fila.Conectar(nome, ct);
    }

    public async Task<Entrega> Esperar(CancellationToken ct, string? nome = null)
    {
        using var prazo = CancellationTokenSource.CreateLinkedTokenSource(ct);
        prazo.CancelAfter(TimeSpan.FromSeconds(8));
        while (true)
        {
            var entrega = await Fila.Obter(nome ?? Fila.Nome, prazo.Token);
            if (entrega is not null) return entrega;
            await Task.Delay(50, prazo.Token);
        }
    }

    public async ValueTask DisposeAsync()
    {
        try { await Fila.ExcluirTeste(CancellationToken.None); }
        finally { await Fila.DisposeAsync(); }
    }
}
```

**Arquivo `tests/Checks/FilaTests.cs`**

```csharp
using Fluxo;
using RabbitMQ.Client.Exceptions;
using Xunit;

public class FilaTests
{
    [Fact]
    public async Task ConfirmadoAindaPrecisaDeAck()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var lab = await Corretor.Criar(ct);
        var fila = lab.Fila;
        await fila.Publicar(fila.Nome, "aviso", ct);
        var item = await lab.Esperar(ct);
        Assert.Equal("aviso", item.Corpo);
        Assert.False(item.Reentregue);
        await fila.Confirmar(item, ct);
        Assert.Null(await fila.Obter(fila.Nome, ct));
    }

    [Fact]
    public async Task RetornaAoFecharSemAck()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var lab = await Corretor.Criar(ct);
        await lab.Fila.Publicar(lab.Fila.Nome, "pendente", ct);
        await lab.Esperar(ct);
        await lab.Reabrir(ct);
        var repetida = await lab.Esperar(ct);
        Assert.True(repetida.Reentregue);
        Assert.Equal("pendente", repetida.Corpo);
        await lab.Fila.Confirmar(repetida, ct);
    }

    [Fact]
    public async Task RotaInexistenteNaoValeComoEnvio()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var lab = await Corretor.Criar(ct);
        await Assert.ThrowsAsync<PublishReturnException>(() =>
            lab.Fila.Publicar(lab.Fila.Nome + ".ausente", "perdido", ct));
    }
}
```

```bash
# Máquina
./m up
./m only FilaTests
./m test
```

Espere 28 casos. Verifique a reentrega após fechar sem ACK e a exceção `PublishReturnException` para uma rota inexistente. Se o ping funciona e o login falha, confira a correspondência entre projeto, `.env` e volume sem imprimir a credencial.

**Desafio.** Force `Reentregue` para `false` na criação de `Entrega`. Rode a classe e restaure. A mensagem perdeu a identidade?

**Resposta comentada.** O corpo é o mesmo. Perdemos uma pista do broker. Duas publicações independentes do mesmo aviso podem chegar ambas em primeira entrega. Deduplicar só quando a pista vale `true` deixaria passar justamente esse caso. E um único nó durável continua sujeito à perda do disco. Para replicação, estude [filas de quórum](https://www.rabbitmq.com/docs/quorum-queues).

**A seguir** · [8. A queda entre duas gravações](08%20-%20A%20queda%20entre%20duas%20grava%C3%A7%C3%B5es.md)
