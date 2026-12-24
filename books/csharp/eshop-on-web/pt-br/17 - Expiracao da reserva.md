# 17. Expiração da reserva e devolução do estoque

## Mapa do capítulo

- Definir a janela da reserva com o relógio do servidor.
- Recusar pagamento depois do prazo, inclusive quando a limpeza ainda não passou.
- Buscar reservas antigas em um `BackgroundService` e reutilizar o cancelamento transacional.
- Envelhecer pedidos de teste no PostgreSQL e confirmar que só o pendente devolve estoque.

## Separe o prazo da operação de limpeza

Ana reserva a caneca e fecha a aba. Se a loja esperar um cancelamento manual, a unidade pode ficar retida para sempre. Damos à reserva uma janela de 30 minutos contados de `PlacedAt`, usando o horário UTC do servidor. Na fronteira exata do prazo, `PlacedAt + Hold <= agora` já indica expiração. O navegador informa a regra de compra. É o backend que decide se ainda pode aceitar o pagamento.

Uma coisa é o pagamento ficar indisponível ao vencer o prazo. Outra é a unidade já ter voltado ao saldo. Para devolver unidades, um processo de fundo procura os pedidos pendentes vencidos. Se a API ficar fora do ar, o prazo continua passando e os dados continuam no PostgreSQL. A varredura pode recuperar o trabalho ao voltar. O cliente pode ver o pedido pendente até o worker registrar a transição. Esse intervalo também aparece em agendas, cupons e vagas guardadas por tempo limitado.

Extraia o anexo desta aula e suba as novas imagens. O schema já tem `PlacedAt` e `Status`. Esta etapa acrescenta a política de expiração e o processo que a aplica. [Arquivos do capítulo 17](arquivos/eshop-capitulo-17.tar.gz)

```bash
archive="$HOME/Downloads/eshop-capitulo-17.tar.gz"
./m listar "$archive"
./m aplicar "$archive"
./m refresh
```

## Reutilize a transação que já sabe liberar uma reserva

Ana reservou a caneca às 14h. Suponha que o processo que procura reservas antigas só passe outra vez às 14h30min40s.

| Relógio da loja | O que podemos concluir |
| --- | --- |
| 14h29min59s | Ainda há prazo para pagar se o pedido continuar pendente |
| 14h30min00s | O limite chegou. A própria tentativa de pagar deve respeitá-lo |
| 14h30min40s | A busca periódica pode encontrar o que continua pendente e liberar o saldo |

Em `OrderLifecycle.IsExpired`, substitua `now` por 14h30 e `Hold` por trinta minutos. A comparação `PlacedAt <= now - Hold` inclui a igualdade. Se trocar `<=` por `<`, o resultado no instante exato muda. O ensaio que envelhece o pedido em 31 minutos passaria com as duas versões. Para distinguir as implementações, mantenha o relógio parado exatamente no limite e tente pagar. Esperar meia hora no computador deixaria o teste à mercê de alguns milissegundos.

O `Program.cs` registra `ReservationExpiry` com `AddHostedService`. Por padrão, o `PeriodicTimer` acorda o worker a cada minuto. O caso de uso `OrderLifecycle.FindExpired` fixa o instante de corte da passagem, 30 minutos antes da consulta. O adaptador busca no PostgreSQL até 100 pedidos pendentes vencidos por página. [Hosted services no ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/host/hosted-services?view=aspnetcore-10.0)

```csharp
await using var transaction = await store.Begin(key, ct);
if (transaction.Order is not { } order || !IsExpired(order, clock.GetUtcNow())) return;

order.Cancel();
await ReleaseAndCommit(transaction, order, ct);
```

O worker cria um novo escopo por candidato e chama `OrderLifecycle.Expire`. A consulta serve para localizar candidatos. A decisão efetiva usa o estado relido sob o lock do pedido. Um pedido que foi pago, já foi cancelado ou ainda está dentro do prazo fica como está. Para um pendente vencido, `Expire` reaproveita a devolução e o commit do cancelamento. Se a API cair, a próxima passagem encontra os pedidos ainda pendentes.

Suponha que duas reservas tenham vencido. Na primeira, o banco recusa a devolução de uma unidade porque ela violaria uma restrição. A segunda reserva é de outro produto. É justo mantê-la presa por mais um minuto?

A captura dentro do `await foreach` permite desfazer a transação da primeira e continuar com a segunda. Registramos o identificador do pedido em caso de produto ausente ou violação de integridade, reconhecida pela classe `23` do código SQL. O próximo ciclo pode tentar de novo. Se o banco inteiro estiver indisponível, a falha chega à captura externa. Se o serviço está parando, o cancelamento deve sair do laço.

E se os cem mais antigos falharem? Repetir sempre a primeira página deixaria o pedido 101 esperando para sempre. Veja em `OrderStore` que a consulta ordena por `PlacedAt` e usa o identificador para desempatar. Mesmo que todos falhem, a página seguinte começa depois da última dupla lida. Saltar cem posições seria perigoso porque as linhas já canceladas saem do conjunto.

O `IAsyncEnumerable<OrderKey>` entrega as chaves ao worker conforme ele percorre as páginas. Cada página já está em memória quando começa o trabalho por pedido. Na passagem seguinte, a busca recomeça pelos mais antigos. Monitore a idade da reserva vencida mais antiga para investigar falhas persistentes. No capítulo 20 vamos testar o pedido 101.

O pagamento verifica o prazo **sob o mesmo bloqueio**. Isso importa no minuto entre a expiração lógica e a próxima varredura. O código consulta o prazo para um pedido pendente e devolve `409` se ele já venceu. Repetir um pagamento que já foi aceito antes do prazo retorna o estado pago. Esse resultado preserva a decisão que já foi gravada, mesmo se o relógio agora estiver além do limite.

`TimeProvider` fornece a hora de criação e a hora da verificação. Ter a mesma fonte torna a regra mais fácil de exercitar com um relógio controlado numa suíte de testes. Neste capítulo vamos manter o temporizador real e alterar a data de registros de teste para simular a passagem do tempo sem esperar 30 minutos.

## Teste o prazo sem esperar meia hora

Crie temporariamente `tests/Shop.Tests/HoldBoundaryTests.cs`. Queremos mudar uma única coisa entre duas compras, o instante em que a loja lê o relógio. Use um pedido novo por caso. Um pedido que já passou a pago responderia à repetição com o mesmo resultado e esconderia o efeito do prazo.

```csharp
using Shop.Application.Ordering;
using Shop.Domain.Ordering;
using Xunit;

namespace Shop.Tests;

public sealed class HoldBoundaryTests
{
    [Theory]
    [InlineData(1799, true)]
    [InlineData(1800, false)]
    public async Task PaymentAtTheBoundary(int seconds, bool allowed)
    {
        var start = DateTimeOffset.UnixEpoch;
        var order = new Order
        {
            BuyerId = Guid.NewGuid(), RequestId = Guid.NewGuid(),
            Recipient = "Ana", Street = "Rua", City = "Cidade",
            PostalCode = "00000", PlacedAt = start
        };
        var store = new MemoryStore(order);
        var service = new OrderLifecycle(store, new FixedClock(start.AddSeconds(seconds)));
        var key = new OrderKey(order.BuyerId, order.Id);
        var ct = TestContext.Current.CancellationToken;
        if (allowed)
            Assert.Equal(OrderStatus.Paid, (await service.Pay(key, ct)).Status);
        else
        {
            var error = await Assert.ThrowsAsync<OrderRejected>(() => service.Pay(key, ct));
            Assert.Equal(OrderIssue.Conflict, error.Issue);
            Assert.Equal(OrderStatus.AwaitingPayment, order.Status);
        }
        Assert.Equal(allowed, store.Committed);
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class MemoryStore(Order order) : IOrderStore, IOrderTransaction
    {
        public Order Order => order;
        public bool Committed { get; private set; }
        public Task<IOrderTransaction> Begin(OrderKey key, CancellationToken ct) =>
            Task.FromResult<IOrderTransaction>(this);
        public Task Commit(CancellationToken ct)
        {
            Committed = true;
            return Task.CompletedTask;
        }
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        public Task Release(int productId, int quantity, CancellationToken ct) =>
            throw new NotSupportedException();
        public IAsyncEnumerable<OrderKey> FindExpired(DateTimeOffset cutoff, CancellationToken ct) =>
            throw new NotSupportedException();
    }
}
```

`FixedClock` responde sempre com a hora escolhida. `MemoryStore` devolve o pedido e anota se a compra foi gravada. Os dois métodos que lançam exceção evidenciam uma suposição desta experiência. A tentativa de pagamento não faz a busca periódica nem devolve o estoque. Para isso temos o ensaio com PostgreSQL.

Rode `./m dotnet test tests/Shop.Tests --filter FullyQualifiedName~HoldBoundaryTests`, troque a comparação do prazo por `<` e repita. Só o caso de 1.800 segundos deve falhar. Restaure `<=` e confira os dois casos. Ao terminar, retire o arquivo temporário da pasta de testes. Na próxima aula o contrato de gravação crescerá para incluir o recibo.

## Exercícios

### 1. Compare um pedido pago com um pendente antigo

```bash
bash scripts/test-expiry.sh
```

O script cria um produto de laboratório com duas unidades e abre dois pedidos com uma unidade cada. Ele paga um deles e espera que os dois sejam gravados. Antes de alterar as datas, `test-expiry.sh` consulta o saldo do produto exclusivo do ensaio no PostgreSQL e exige zero. Medir esse zero no navegador depois de adiantar a expiração criaria uma corrida com o worker. Só após a conferência o script executa `scripts/age-reservations.sql` para colocar apenas os pedidos identificados pelo exercício 31 minutos no passado. A suíte consulta a API enquanto o worker real faz a limpeza. A espera pode levar até a próxima passagem do temporizador. O produto do exercício é ocultado na saída do script.

O pendente torna-se `Cancelled`, o pago continua `Paid` e o saldo volta de zero para um. Em seguida o teste tenta pagar o cancelado, recebe `409`, repete o cancelamento e confirma que o saldo continua em um. Assim o exercício verifica o que voltou para venda e o que ficou comprometido com a compra já paga. As duas compras ficam no histórico da conta de teste.

### 2. Leia o resultado no PostgreSQL

Use a consulta depois do script para conferir as reservas recentes do exercício. Abra a migration `Orders` se precisar localizar as colunas. Rode na base do laboratório.

```bash
docker compose exec -T database psql -U shop -d eshop -v ON_ERROR_STOP=1 <<'SQL'
SELECT o."Recipient", o."Status", l."Quantity", p."Available"
FROM orders AS o
JOIN order_lines AS l ON l."OrderId" = o."Id"
JOIN products AS p ON p."Id" = l."ProductId"
WHERE o."Recipient" LIKE 'ExpiryLab-%'
ORDER BY o."PlacedAt" DESC, o."Recipient"
LIMIT 10;
SQL
```

Para a execução mais recente, procure um destinatário com sufixo `-pago` e outro com `-pendente`. Ambos mostram uma unidade no pedido. A coluna `Available` é o saldo atual do produto compartilhado pelos dois e deve mostrar `1`. A separação entre quantidade comprada e quantidade ainda disponível ajuda a interpretar o resultado.

### 3. Desenhe o que acontece durante uma queda

Imagine que o PostgreSQL fique indisponível ao chegar a hora da varredura. Quais dados permitem retomar depois? O pedido ainda guarda `PlacedAt` e `Status`, e a consulta não depende de um temporizador criado para cada compra. Quando o banco retorna, a mesma regra encontra o pendente vencido. Em outra aplicação, pense no que precisa ser durável para que uma tarefa recorrente saiba o que ficou para trás.

## Confira e guarde

Rode `docker compose down` para encerrar preservando o volume. Você já tem os estados de compra ligados às reservas e consegue explicar por que vencer o prazo, mudar o estado e devolver o saldo são passos que precisam concordar. Na próxima parte vamos guardar uma mensagem na outbox junto da transação que confirma o pagamento.

[Voltar ao capítulo 16](16%20-%20Pagamento%20e%20cancelamento.md) · [Sumário](Sum%C3%A1rio.md) · [Próximo capítulo · Pagamento e outbox](18%20-%20Pagamento%20e%20outbox.md)
