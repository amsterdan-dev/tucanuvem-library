# 16. Pagamento simulado e cancelamento

## Mapa do capítulo

- Distinguir aceitar uma reserva de confirmar um pagamento.
- Mudar o estado do pedido e devolver o estoque em uma única transação quando houver cancelamento.
- Resolver a disputa entre pagamento e cancelamento e preservar o efeito de cada repetição.
- Testar no navegador e no HTTP qual transição venceu e qual saldo sobrou.

## Defina as transições e seus efeitos

Ana fez o pedido da caneca e recebeu a confirmação de que a unidade foi reservada. Ela ainda pode pagar ou desistir. Se pagar, a reserva fica com a compra. Se cancelar enquanto aguarda pagamento, a unidade volta ao saldo. Se o pedido já estiver pago, devolver dinheiro e devolver produto envolvem outras regras. Neste capítulo o cancelamento devolve `409` para o pedido pago.

![Um pedido pendente pode ser pago ou cancelado. Cancelar devolve a unidade uma única vez.](imagens/pagamento.png)

Comece com saldo dois. Ao aceitar o pedido de uma unidade, a loja deixa uma livre. Pagar mantém uma livre. Cancelar o pedido ainda pendente devolve a unidade e deixa duas livres. Imagine repetir o cancelamento. Se você conferir só a resposta `200`, como saberá se o saldo foi indevidamente para três? Use o mesmo pedido nas duas chamadas e confira o produto depois de cada uma.

| Estado atual | Pedido para pagar | Pedido para cancelar |
| --- | --- | --- |
| `AwaitingPayment` | Vai para `Paid` e conserva o saldo reservado. | Vai para `Cancelled` e devolve as unidades. |
| `Paid` | Retorna `Paid` sem cobrar ou baixar estoque novamente. | Retorna `409`. |
| `Cancelled` | Retorna `409`. | Retorna `Cancelled` sem devolver estoque novamente. |

O pagamento é o **sandbox local**, uma simulação. A ação só muda o estado na nossa base e não recebe dados de cartão. `Shop__SandboxPayments` habilita a operação no Compose de desenvolvimento. O backend também verifica a configuração antes de executar o comando. Numa integração real, a confirmação confiável viria do provedor, com identidade e semântica de repetição próprias. O redirecionamento do navegador, sozinho, apenas indica onde a pessoa chegou.

Extraia o anexo do capítulo 16 sobre o capítulo 15 e regenere o contrato. [Arquivos do capítulo 16](arquivos/eshop-capitulo-16.tar.gz)

```bash
archive="$HOME/Downloads/eshop-capitulo-16.tar.gz"
./m listar "$archive"
./m aplicar "$archive"
./m refresh
```

## Use o estado que o banco confirmou

`Shop.Application/Ordering/OrderLifecycle.cs` tem os casos de uso `Pay` e `Cancel`. Eles recebem o comprador e o ID por `OrderKey` e abrem a transação pela porta `IOrderStore`. O adaptador `Shop.Api/Persistence/OrderStore.cs` adquire o lock do pedido e só então carrega o estado pelo comprador e pelo número. A API decide se o simulador está habilitado e converte `OrderRejected` em HTTP. A regra sobre qual transição pode acontecer fica na aplicação e no domínio.

```csharp
await using var transaction = await store.Begin(key, ct);
var order = RequireOrder(transaction);
if (order.Status == OrderStatus.Cancelled) return order;
if (!order.Cancel())
    throw new OrderRejected(OrderIssue.Conflict, "O pedido pago precisa de um fluxo de estorno.");

await ReleaseAndCommit(transaction, order, ct);
```

Uma requisição que espera pelo lock lê o estado depois que a primeira termina. Se o pagamento ganhar, o cancelamento verá `Paid`. Se o cancelamento ganhar, o pagamento verá `Cancelled`. `ReleaseAndCommit` pede ao adaptador para devolver as unidades em ordem de produto e confirmar a escrita.

O teste de estado antes do laço protege o efeito que queremos executar uma vez. Gravar `Cancelled` e liberar as unidades fazem parte da mesma transação. Se uma baixa reversa falhar, o pedido não fica cancelado com parte do saldo ainda reservado. A atualização incrementa o saldo mesmo se um administrador desativou o produto enquanto havia um pedido pendente. A visibilidade do produto não decide se uma reserva anterior precisa ser devolvida.

O detalhe em `pedidos.$orderId.tsx` mostra as ações para um pedido pendente e atualiza o loader após a resposta. Um botão desabilitado enquanto a ação está em andamento melhora a experiência naquela aba. O bloqueio e a regra de transição protegem a operação também quando duas abas ou dois processos enviam comandos.

Abra o mesmo pedido pendente em duas abas da mesma conta. Cancele na primeira e tente pagar na segunda sem atualizar. Se a segunda ainda exibir a ação, procure o `409` na rede. O tratamento do conflito chama `router.invalidate()` para reler o pedido. Confira o aviso, o estado **Cancelado** e a saída dos botões de pagamento e cancelamento.

## Exercícios

### 1. Pague um pedido e cancele outro

Escolha uma unidade da caneca em um carrinho vazio. Antes de criar o pedido, consulte `./m curl -fsS http://127.0.0.1:5214/api/catalog/2` e anote `available`. A lista de produtos não mostra o saldo numérico. Repita a consulta depois de reservar e novamente depois de clicar em **Simular pagamento** no detalhe. Uma unidade sai na reserva. O pagamento mantém esse saldo e o pedido mostra **Pago**.

Faça outra compra da mesma caneca. Compare os saldos antes de reservar, após reservar e depois de clicar em **Cancelar pedido**. Sem outras compras, só a unidade da segunda reserva volta. Recarregue o detalhe e confira **Cancelado**.

### 2. Dispare os dois comandos juntos

```bash
docker compose -f compose.yaml -f compose.browser.yaml run --rm --no-deps browser \
  node node_modules/@playwright/test/cli.js test chapter16.spec.ts
```

O cenário do anexo percorre os botões no Chromium e testa as repetições pelo HTTP. Numa terceira compra ele dispara pagamento e cancelamento ao mesmo tempo. Uma resposta deve ser `200` e outra `409`. O saldo final precisa indicar uma devolução se o cancelamento venceu, ou a manutenção da reserva se o pagamento venceu. Se o teste citasse apenas os status HTTP, poderia deixar passar uma devolução duplicada no banco.

### 3. Escolha o que acontece numa integração real

Imagine que o provedor avise que recebeu um pagamento depois que a reserva já foi liberada. Escreva quais estados precisam existir, quem deve validar a mensagem do provedor e como sua equipe descobriria que há uma ação de estorno pendente. A política local rejeita pagamento tardio. Uma integração com dinheiro real também precisa reconciliar o que ocorreu fora da nossa transação.

## Confira e guarde

As compras pagas do laboratório conservam as unidades reservadas. Faça os exercícios no próprio banco de demonstração. Agora resta devolver sem intervenção de Ana as unidades de um pedido pendente que passou do prazo.

[Voltar ao capítulo 15](15%20-%20Recuperacao%20da%20tentativa.md) · [Sumário](Sum%C3%A1rio.md) · [Próximo capítulo · Expiração da reserva](17%20-%20Expiracao%20da%20reserva.md)
