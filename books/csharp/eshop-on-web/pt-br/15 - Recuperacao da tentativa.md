# 15. Recupere uma tentativa de checkout

## Mapa do capítulo

- Entender por que uma resposta perdida deixa o resultado de uma escrita incerto.
- Usar a mesma chave para repetir ou consultar a tentativa de um comprador.
- Ligar a entrega e as páginas de pedidos ao cliente gerado do OpenAPI.
- Exibir o novo resumo quando o carrinho mudar e esperar outra confirmação.
- Perder uma resposta de propósito no Chromium e recuperar o mesmo pedido após recarregar.

## Separe a resposta do resultado gravado

Ana clicou para confirmar a compra e viu um erro de conexão. Em outra aba, Bruno mudou a quantidade e recebeu um novo resumo antes da confirmação. Em qual caso você consultaria o resultado de uma tentativa que já existe? Em qual pediria outro clique? Antes de continuar, anote o que espera encontrar em **pedidos**, **quantidades das linhas** e **saldo** logo após o primeiro clique. Contar pedidos ao fim do exercício pode esconder uma compra criada cedo demais.

Ana envia o endereço para reservar a caneca. O PostgreSQL confirma a transação e a conexão cai antes de o navegador receber a resposta. Do ponto de vista de Ana, o botão falhou. Do ponto de vista da loja, já existe um pedido e o estoque já foi reduzido. Um novo envio com outra chave faria outra tentativa, caso um carrinho estivesse disponível novamente. Se o cliente ainda conhece a chave anterior, ele pode perguntar por aquele resultado ou, quando for adequado, repetir o mesmo comando.

A chave representa **uma tentativa de checkout**. O comprador vem da sessão. Usamos `(BuyerId, RequestId)` para procurar o pedido e manter a unicidade no banco. Se uma tentativa com a mesma chave e os mesmos dados normalizados já tiver sido aceita, o caso de uso devolve o pedido anterior antes de procurar o carrinho. Essa ordem é essencial porque o checkout aceito já consumiu o carrinho. Se a chave existir com outro endereço ou outro resumo, o `409` pede uma decisão explícita em vez de tratar a mudança como a mesma operação.

## Ligue a recuperação à interface

Extraia o anexo na raiz da loja do capítulo 14. Ele acrescenta a leitura da tentativa e as páginas de entrega, pedidos e detalhe. Depois atualize o contrato e o cliente. [Arquivos do capítulo 15](arquivos/eshop-capitulo-15.tar.gz)

```bash
archive="$HOME/Downloads/eshop-capitulo-15.tar.gz"
./m listar "$archive"
./m aplicar "$archive"
./m refresh
```

| Onde olhar | Decisão |
| --- | --- |
| `OrderingEndpoints.cs` e `CheckoutEndpoints.cs` | `GET /api/orders/attempts/{requestId}` procura somente tentativas do comprador autenticado. Uma chave alheia ou ausente devolve `404`. |
| `Shop.Application/Checkout/PlaceOrder.cs` | Procura a mesma chave depois de adquirir o bloqueio do comprador e antes de reservar novamente. |
| `apps/storefront/src/routes/checkout.tsx` | Gera o UUID antes de enviar, guarda a chave em `sessionStorage` e consulta a tentativa depois de recarregar. |
| `apps/storefront/src/routes/pedidos.index.tsx` e `pedidos.$orderId.tsx` | Consultam pedidos no servidor, usando o cookie da pessoa. A navegação após autenticar aceita um destino da própria loja. |

Mapeie os efeitos esperados da chave. Eles explicam o que o cliente pode fazer com uma resposta incompleta.

| Situação | Resultado |
| --- | --- |
| Primeira tentativa aceita | Cria um pedido, consome o carrinho e permite ao cliente abrir o detalhe. |
| Repetição com a mesma chave, endereço e resumo | Retorna o mesmo ID sem outra baixa. |
| Repetição com a mesma chave e outro endereço ou resumo | Retorna `409` e preserva o pedido anterior. |
| Resumo desatualizado antes de o pedido existir | Retorna `409` com o resumo atual. A interface espera outra confirmação. |
| Consulta com a própria chave depois do commit | Retorna o pedido que já foi gravado. |
| Consulta antes de existir um pedido, ou por outra conta | Retorna `404`. Antes do commit, a tentativa original ainda pode estar em andamento. |

O aplicativo guarda só o UUID por aba e por conta. O endereço fica no formulário e, após a gravação, no pedido protegido pela sessão. A chave sobrevive ao reload na mesma aba quando o navegador permite `sessionStorage`. Se a aba for fechada ou o armazenamento estiver indisponível, a lista **Seus pedidos** ainda ajuda a recuperar o que foi gravado. Em ambos os caminhos, conhecer um UUID não dá acesso ao pedido de outro comprador. [sessionStorage no navegador](https://developer.mozilla.org/en-US/docs/Web/API/Window/sessionStorage)

`crypto.randomUUID()` exige um contexto seguro no navegador. Use `127.0.0.1` para abrir a loja local e HTTPS quando ela estiver publicada. O `compose.browser.yaml` deste capítulo aproxima o teste desse ambiente. O Chromium compartilha a rede do storefront e usa `http://127.0.0.1:3000`. A API e o Mailpit continuam alcançáveis pelos nomes dos serviços. [Contextos seguros no navegador](https://developer.mozilla.org/en-US/docs/Web/Security/Defenses/Secure_Contexts) · [Redes de serviços no Compose](https://docs.docker.com/reference/compose-file/services/#network_mode)

```typescript
const requestId = attempt() ?? crypto.randomUUID()
setAttempt(requestId)
pendingCheckout(storageKey(), requestId)
```

O bloqueio permite que duas chamadas com a mesma chave do mesmo comprador se encontrem em ordem, e o índice único protege o banco. Essa garantia cobre pedidos aceitos com aquela chave. O catálogo e o carrinho podem mudar após uma tentativa rejeitada, e a loja decide novamente quando ainda não há pedido. O laboratório não persiste um registro separado para todos os erros. Essa é uma decisão de contrato, que pode ser diferente em uma integração de pagamento que precise registrar até as tentativas negadas.

## Mostre a mudança antes de reenviar

A rota de entrega envia as linhas de `summary()` junto do endereço. `shopFetch` inclui o corpo JSON em `ShopHttpError.data`, para a página interpretar a resposta tipada `CheckoutConflict`. Se o `409` trouxer `summary`, a página troca o resumo exibido, encerra aquela tentativa e oferece **Confirmar resumo e criar pedido**. O endereço continua no formulário. Ao clicar, Ana envia uma chave nova e os valores que acabou de conferir. Um erro de rede tem outra consequência. A página conserva a chave, pois a primeira requisição pode ter chegado ao commit.

Por que enviar também `name`? Imagine que o administrador mudou “Caneca azul” para “Caneca verde”, mantendo o código e o preço. O total continua igual. A pessoa precisa ver o novo nome e confirmar de novo. Teste com o comprador e o administrador em perfis de navegador separados para manter as duas sessões.

## Exercícios

### 1. Passe da entrega ao detalhe do pedido

Entre com uma conta de laboratório, adicione a caneca e abra **Ir para entrega** no carrinho. Preencha dados fictícios e clique em **Reservar e criar pedido**. O detalhe mostra a entrega, as linhas e o total com estado **Aguardando pagamento**. A lista **Seus pedidos** permite abrir o mesmo pedido depois de recarregar. Se precisar entrar antes de preencher a entrega, o link da conta carrega só um destino conhecido da aplicação.

### 2. Faça a resposta se perder depois do commit

```bash
docker compose -f compose.yaml -f compose.browser.yaml run --rm --no-deps browser \
  node node_modules/@playwright/test/cli.js test chapter15.spec.ts
```

O cenário do anexo deixa o servidor concluir o `POST` e interrompe sua entrega à página. O navegador mostra o erro de rede e conserva a chave. Depois do reload, a consulta encontra o pedido. O teste repete o `POST`, verifica que o ID é o mesmo, confere uma única baixa no saldo e testa tanto um endereço diferente quanto o acesso de outra conta. O produto do exercício vem do seed e precisa de saldo disponível. Em um catálogo com dados de outros exercícios, você pode rodar os testes num volume dedicado.

### 3. Mude a quantidade com o checkout aberto

O segundo cenário de `chapter15.spec.ts` muda a quantidade pela API da mesma conta, enquanto a entrega ainda mostra uma unidade. O primeiro clique atualiza o resumo para duas unidades. O teste confirma que a lista de pedidos continua vazia e o estoque mantém o saldo anterior. Após clicar em **Confirmar resumo e criar pedido**, o pedido é criado e o estoque cai em duas unidades. Para repetir manualmente, abra a entrega e o carrinho em duas abas da mesma sessão.

### 4. Compare o preço atual com o preço do pedido

Depois de fazer uma compra da caneca, consulte os dois valores no banco do seu laboratório. A atualização do exercício fica dentro de uma transação desfeita por `ROLLBACK`. O valor que a leitura de pedidos usa vem de `order_lines`.

```bash
docker compose exec -T database psql -U shop -d eshop -v ON_ERROR_STOP=1 <<'SQL'
BEGIN;
UPDATE products SET "Price" = 99.00 WHERE "Id" = 2;
SELECT p."Price" AS preco_atual, l."UnitPrice" AS preco_do_pedido, l."Quantity"
FROM order_lines AS l
JOIN products AS p ON p."Id" = l."ProductId"
WHERE p."Id" = 2;
ROLLBACK;
SQL
```

O catálogo aparece com `99.00` dentro da transação, enquanto uma linha comprada com o preço original continua com `8.50`. O rollback restaura o preço do catálogo. Em outro projeto, use esse exercício para localizar quais dados devem continuar explicando uma decisão passada.

## Confira e guarde

Guarde os arquivos da entrega e o cliente atualizado. Neste ponto já conseguimos criar e recuperar um pedido pendente. O próximo passo é decidir como mudar seu estado e o que fazer com a reserva quando uma compra for cancelada.

[Voltar ao capítulo 14](14%20-%20Checkout%20e%20reserva%20atomica.md) · [Sumário](Sum%C3%A1rio.md) · [Próximo capítulo · Pagamento e cancelamento](16%20-%20Pagamento%20e%20cancelamento.md)
