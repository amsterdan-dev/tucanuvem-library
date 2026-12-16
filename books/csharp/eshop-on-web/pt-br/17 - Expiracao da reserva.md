# 17. Expiração da reserva e devolução do estoque

## Mapa do capítulo

- Definir a janela da reserva com o relógio do servidor.
- Recusar pagamento depois do prazo, inclusive quando a limpeza ainda não passou.
- Buscar reservas antigas em um `BackgroundService` e reutilizar o cancelamento transacional.
- Envelhecer pedidos de teste no PostgreSQL e confirmar que só o pendente devolve estoque.

## Separe o prazo da operação de limpeza

Ana reserva a caneca e fecha a aba. Se a loja esperar um cancelamento manual, a unidade pode ficar retida para sempre. Damos à reserva uma janela de 30 minutos contados de `PlacedAt`, usando o horário UTC do servidor. Na fronteira exata do prazo, `PlacedAt + Hold <= agora` já indica expiração. O navegador informa a regra de compra. É o backend que decide se ainda pode aceitar o pagamento.

Uma coisa é o pagamento ficar indisponível ao vencer o prazo. Outra é a unidade já ter voltado ao saldo. Para devolver unidades, um processo de fundo procura os pedidos pendentes vencidos. Se a API ficar fora do ar, o prazo continua passando e os dados continuam no PostgreSQL. A varredura pode recuperar o trabalho ao voltar. O cliente pode ver o pedido pendente até o worker registrar a transição. Esse intervalo também aparece em agendas, cupons e vagas guardadas por tempo limitado.

Extraia o anexo final do sexto checkpoint e suba as novas imagens. O schema já tem `PlacedAt` e `Status`. Esta etapa acrescenta a política de expiração e o processo que a aplica. [Arquivos do capítulo 17](arquivos/eshop-capitulo-17.tar.gz)

```bash
archive="$HOME/Downloads/eshop-capitulo-17.tar.gz"
tar -tzf "$archive"
tar -xmzf "$archive"
shop_refresh
```

## Reutilize a transação que já sabe liberar uma reserva

O `Program.cs` registra `ReservationExpiry` com `AddHostedService`. A cada minuto o `PeriodicTimer` acorda o worker, que chama `OrderLifecycle.FindExpired` em um escopo. É o caso de uso que calcula o limite de 30 minutos; o adaptador consulta no PostgreSQL um lote de até 100 pedidos pendentes. O tamanho do lote e a frequência da varredura podem ser ajustados conforme o atraso tolerado e o volume observado. [Hosted services no ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/host/hosted-services?view=aspnetcore-10.0)

```csharp
await using var transaction = await store.Begin(key, ct);
if (transaction.Order is not { } order || !IsExpired(order, clock.GetUtcNow())) return;

order.Cancel();
await ReleaseAndCommit(transaction, order, ct);
```

O worker cria um novo escopo por candidato e chama `OrderLifecycle.Expire`. A consulta serve para localizar candidatos. A decisão efetiva usa o estado relido sob o lock do pedido. Um pedido que foi pago, já foi cancelado ou ainda está dentro do prazo fica como está. Para um pendente vencido, `Expire` reaproveita a devolução e o commit do cancelamento. Se a API cair, a próxima passagem encontra os pedidos ainda pendentes.

O pagamento verifica o prazo **sob o mesmo bloqueio**. Isso importa no minuto entre a expiração lógica e a próxima varredura. O código consulta o prazo para um pedido pendente e devolve `409` se ele já venceu. Repetir um pagamento que já foi aceito antes do prazo retorna o estado pago. Esse resultado preserva a decisão que já foi gravada, mesmo se o relógio agora estiver além do limite.

`TimeProvider` fornece a hora de criação e a hora da verificação. Ter a mesma fonte torna a regra mais fácil de exercitar com um relógio controlado numa suíte de testes. Neste capítulo vamos manter o temporizador real e alterar a data de registros de teste para simular a passagem do tempo sem esperar 30 minutos.

## Exercícios

### 1. Compare um pedido pago com um pendente antigo

```bash
bash scripts/test-expiry.sh
```

O script cria um produto de laboratório com duas unidades e abre dois pedidos com uma unidade cada. Ele paga um deles, espera que os dois sejam gravados e executa `scripts/age-reservations.sql` para colocar apenas os pedidos identificados pelo exercício 31 minutos no passado. A suíte consulta a API enquanto o worker real faz a limpeza. A espera pode levar até a próxima passagem do temporizador. O produto do exercício é ocultado na saída do script.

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
