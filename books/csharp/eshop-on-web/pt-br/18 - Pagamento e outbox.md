# 18. Grave o pagamento e a outbox juntos

## Mapa do capítulo

- Distinguir a confirmação da compra do envio de um recibo.
- Gravar a intenção de enviar junto com o estado `Paid` no PostgreSQL.
- Usar a identidade do pedido para limitar a uma notificação por pagamento confirmado.
- Aplicar a migration e observar o que fica durável quando nenhum processo está enviando e-mail.

## Decida o que a compra promete

Ana paga a caneca. Ela precisa conseguir abrir o pedido e ver **Pago** mesmo que o servidor de e-mail esteja fora do ar. Ela também espera receber o recibo quando o serviço voltar. Se gravarmos `Paid` e depois tentarmos enviar, uma queda entre os dois passos pode deixar a loja sem registro de que um e-mail ficou pendente. Se enviarmos antes do commit, Ana pode receber uma confirmação de um pagamento que a loja acabou revertendo.

Chamamos de **transactional outbox** a tabela que guarda a intenção de comunicar um fato, escrita na mesma transação do fato. Aqui é uma notificação de pagamento. O commit registra `Paid` e uma linha em `order_notices`. No capítulo seguinte, um worker em segundo plano na API vai ler essa linha e conversar com o SMTP. Assim definimos duas garantias distintas. O banco confirma juntos o estado do pedido e o trabalho pendente. O envio ao serviço externo tem seu próprio ciclo de tentativas. [Transações no EF Core](https://learn.microsoft.com/en-us/ef/core/saving/transactions)

Continue no laboratório do capítulo 17. Vamos separar a gravação da outbox da execução do worker para observar a fila pendente antes do primeiro envio. A telemetria e o ambiente de staging ficam para os próximos capítulos.

## Acrescente a mensagem ao commit do pagamento

Baixe o anexo e extraia na raiz da loja. Ajuste `archive` se o navegador usar outra pasta. Os arquivos substituídos e o cenário de teste estão no anexo. [Arquivos do capítulo 18](arquivos/eshop-capitulo-18.tar.gz)

```bash
archive="$HOME/Downloads/eshop-capitulo-18.tar.gz"
./m listar "$archive"
./m aplicar "$archive"
```

`OrderLifecycle.Pay` decide se o pedido pode mudar para `Paid` e se deve enfileirar o recibo. A porta `IOrderTransaction` ganha `QueueReceipt`. No adaptador `OrderStore`, essa operação busca o e-mail do comprador e adiciona `OrderNotice` no mesmo `ShopDb` que acompanha o pedido. A próxima chamada a `Commit` salva o estado e a mensagem na transação que já mantém o lock.

```csharp
if (order.Status == OrderStatus.Paid) return order;
// Depois das verificações de prazo e transição:
await transaction.QueueReceipt(now, ct);
await transaction.Commit(ct);
```

A primeira confirmação gera a notificação. Uma repetição retorna `Paid` antes de enfileirar outra. O lock permite observar a transição em ordem e a chave primária `OrderId` impõe uma mensagem por pedido no banco. Se a loja passar a emitir eventos diferentes para o mesmo pedido, a identidade da mensagem precisará incluir o tipo de evento ou outra chave estável.

| Campo | O que representa |
| --- | --- |
| `OrderId` | Identidade da mensagem neste fluxo e vínculo com o pedido. |
| `Recipient` | Endereço que a loja escolheu na confirmação. O worker não consulta de novo um perfil que pode ter mudado. |
| `AvailableAt` | Primeira hora em que podemos tentar. Depois de uma falha passa a representar o próximo horário. |
| `Lease` e `LeaseUntil` | Identidade e validade da posse temporária de uma tentativa de envio. |
| `Failures` e `SentAt` | Número de falhas tratadas e horário em que a entrega ao SMTP foi registrada. |

Em `ShopDb`, o índice parcial em `(AvailableAt, OrderId)` inclui as linhas com `SentAt IS NULL`. Ele acompanha a consulta que o worker fará por mensagens pendentes. A linha guarda o suficiente para montar um recibo com link. Endereço de entrega e detalhes de pagamento continuam nos dados do pedido. Em uma aplicação real, decida por quanto tempo guardar a outbox e quem pode ler seus dados, pois ela contém o e-mail do destinatário.

## Exercícios

### 1. Estenda o banco sem reescrever os pedidos

Gere a migration uma vez, preservando os arquivos e o volume dos capítulos anteriores.

```bash
./m dotnet restore Shop.slnx --locked-mode
./m shell -ec 'dotnet tool restore
  dotnet ef migrations add OrderConfirmationOutbox --project src/Shop.Api --output-dir Persistence/Migrations'
./m refresh
```

Leia a operação `CreateTable` no `Up`. Procure a chave primária e estrangeira de `OrderId` e o filtro do índice. A migration cria a tabela para as próximas confirmações. Compras já pagas em capítulos anteriores continuam com os valores gravados. Carregar recibos históricos exigiria uma operação explícita com outra política de envio.

**Faça uma previsão.** Se a mudança para `Paid` funcionar, mas o banco recusar a gravação do aviso, o que uma nova consulta deve mostrar? No capítulo 20, `IfTheOutboxInsertFailsThePaymentDoesNotCommit` força essa recusa. Procure o pedido ainda pendente e a ausência do aviso antes de tentar pagar novamente.

### 2. Pague duas vezes e cancele outro pedido

```bash
bash scripts/test-outbox-commit.sh
```

O Chromium cria uma conta na loja, usa a mensagem recebida pelo Mailpit para confirmar o e-mail e envia dois pagamentos para um mesmo pedido. Também cancela outro pedido. O script consulta apenas os dois pedidos do exercício. O resultado `Paid|1|0` indica um pedido pago com uma notificação persistida e zero envios registrados. `Cancelled|0|0` indica que cancelar não gerou um recibo. Use o banco de demonstração e mantenha estoque da caneca (`Id = 2`) para os exercícios de compra deste bloco.

### 3. Localize a transação de outro processo

Desenhe a confirmação de inscrição em um curso que envia e-mail. Quais informações a equipe precisa gravar juntas? O que aconteceria se a mensagem fosse enviada antes do commit? Escreva uma chave que signifique «uma confirmação desta inscrição». Assim fica claro o que pode ser repetido e o que deve ser contado uma única vez.

Nesta etapa, um recibo pendente e nenhum envio são o resultado esperado. Ainda não existe uma tarefa retirando mensagens da fila. Repetir essa contagem com a versão do capítulo 19 criaria uma disputa entre a consulta e o envio. Deixe a linha pendente e acompanhe o que a próxima versão da loja fará com ela.

## Confira e guarde

Guarde a migration com o snapshot e os arquivos do capítulo. Os pedidos pagos já registram a intenção de enviar. No próximo capítulo um worker vai disputar a linha pendente, enviar pelo SMTP e retomar depois de uma falha.

[Voltar ao capítulo 17](17%20-%20Expiracao%20da%20reserva.md) · [Sumário](Sum%C3%A1rio.md) · [Próximo capítulo · Entrega e recuperação do e-mail](19%20-%20Entrega%20e%20recuperacao%20do%20email.md)
