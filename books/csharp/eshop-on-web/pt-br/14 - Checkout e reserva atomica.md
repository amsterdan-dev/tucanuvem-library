# 14. Checkout e reserva atômica

## Mapa do capítulo

- Definir o ponto em que uma intenção vira pedido com estoque reservado.
- Separar o caso de uso do adaptador EF Core com a direção de dependências da Clean Architecture.
- Conferir o resumo que a pessoa aceitou antes de alterar o saldo.
- Reservar com um `UPDATE` condicionado ao saldo e verificar as linhas afetadas.
- Provar no PostgreSQL a disputa pela última unidade e o rollback de um pedido com vários produtos.

## Defina o resultado inteiro da operação

Ana e Bruno leram que havia uma caneca. Cada um adicionou uma ao carrinho. A loja só pode aceitar um pedido para aquela unidade. Se o carrinho tiver três produtos, a loja também precisa decidir o que acontece quando apenas dois cabem no saldo. O contrato que escolhemos é reservar todos, gravar o pedido com os preços do servidor e consumir o carrinho na mesma transação. Uma falha em qualquer linha desfaz as baixas que já ocorreram e preserva o carrinho para que a pessoa possa ajustá-lo.

Baixe e aplique o anexo sobre o capítulo 13. Este passo adiciona o caso de uso, o adaptador PostgreSQL, a rota HTTP e os cenários do laboratório. A modelagem de banco de `Orders` já atende à operação. [Arquivos do capítulo 14](arquivos/eshop-capitulo-14.tar.gz)

```bash
archive="$HOME/Downloads/eshop-capitulo-14.tar.gz"
tar -tzf "$archive"
tar -xmzf "$archive"
```

| Peça | O que ela decide |
| --- | --- |
| `Shop.Application/Checkout/PlaceOrder.cs` | Valida e normaliza a entrega, procura uma tentativa anterior, carrega o carrinho, compara o resumo confirmado e só então reserva e monta o pedido. |
| `Shop.Application/Checkout/CheckoutStore.cs` | Declara o contrato de que o caso de uso precisa para trabalhar com uma transação. |
| `Shop.Api/Persistence/CheckoutStore.cs` | Implementa a transação, o bloqueio do carrinho, os bloqueios dos produtos e a gravação com EF Core. |
| `Shop.Api/Catalog/CatalogStock.cs` | Altera o saldo e a revisão do produto no banco. |
| `Shop.Api/Ordering/CheckoutEndpoints.cs` | Lê o comprador da sessão, chama o caso de uso e converte o resultado para HTTP. |

`Shop.Application` referencia `Shop.Domain`. Ele conhece uma interface de persistência que fala a linguagem do checkout, com operações como `Reserve` e `Commit`. A API injeta a implementação que conhece o EF Core. Isso permite testar a ordem das decisões sem subir o banco, enquanto o teste integrado verifica as garantias que dependem do PostgreSQL. A separação funciona também num backend de agenda. Um caso de uso descreve as condições para confirmar a reserva, e o adaptador concretiza o bloqueio ou a constraint no armazenamento escolhido.

## Confira o resumo e reserve na mesma transação

Ana viu a caneca a US$ 8,50. Se o preço subir a US$ 10 enquanto ela preenche o endereço, a loja deve mostrar o novo total antes de criar o pedido. O mesmo vale se o carrinho mudou em outra aba, mesmo quando o total ficou igual. Por isso `POST /api/orders` recebe `confirmedItems` com `productId`, `quantity` e `unitPrice` de cada linha exibida. O preço enviado representa o que foi visto. O preço que vai para o pedido vem do catálogo.

O adaptador adquire o bloqueio do carrinho do comprador. Na mesma transação, lê os produtos por ordem de ID usando `FOR UPDATE`. Assim a comparação usa os preços e as quantidades atuais, e outra escrita nos produtos precisa esperar até o fim dessa transação. Ordenar os IDs também evita que dois checkouts bloqueiem os mesmos produtos em ordens opostas.

```sql
SELECT * FROM products
WHERE "Id" = ANY (@productIds)
ORDER BY "Id"
FOR UPDATE;
```

Após preparar a lista com os valores do servidor, `PlaceOrder` compara cada item, quantidade e preço unitário. Se encontrar uma diferença, retorna `409` com `summary` contendo as linhas e o total atuais. O resultado também pode trazer um resumo vazio se o carrinho foi esvaziado. A transação termina sem gravar pedido ou baixar estoque. Os demais conflitos de checkout, como indisponibilidade de estoque, vêm com `summary` nulo. No capítulo 15 a interface vai tratar os dois resultados.

## Faça o saldo decidir dentro da escrita

Um `SELECT` seguido de uma baixa incondicional deixaria uma janela de concorrência entre as duas operações. No adaptador, usamos um `UPDATE` que inclui o ID, o estado ativo e o saldo mínimo como condições. A intenção do comando enviado ao PostgreSQL é esta. Os nomes dos parâmetros dependem do provedor.

```sql
UPDATE products
SET "Available" = "Available" - @quantity, "Revision" = @revision
WHERE "Id" = @productId AND "Active" AND "Available" >= @quantity;
```

Se duas escritas disputam a mesma linha, a segunda pode esperar a primeira. No isolamento padrão `Read Committed`, o PostgreSQL reavalia a condição sobre a versão atualizada. Se já não houver saldo, o comando afeta zero linhas. Zero também cobre produto ausente ou inativo. Como os três casos significam que a reserva falhou, a API devolve `409` com uma mensagem de indisponibilidade. Se uma tentativa concorrente fizer rollback, o saldo continua disponível para a próxima. [Isolamento no PostgreSQL](https://www.postgresql.org/docs/18/transaction-iso.html#XACT-READ-COMMITTED)

`ExecuteUpdateAsync` executa o comando assim que é chamado e informa quantas linhas mudou. Ele não espera o `SaveChangesAsync` e não atualiza entidades já rastreadas. A leitura bloqueante usa `AsNoTracking` para obter os preços e nomes que entrarão no pedido. `Reserve` devolve se o comando alterou uma linha. O saldo e a revisão mudam juntos, e uma tela administrativa que tinha a revisão anterior consegue detectar a mudança. [ExecuteUpdate no EF Core](https://learn.microsoft.com/en-us/ef/core/saving/execute-insert-update-delete) · [Transações no EF Core](https://learn.microsoft.com/en-us/ef/core/saving/transactions)

```csharp
await using var transaction = await store.Begin(buyerId, ct);
// O caso de uso carrega o carrinho, bloqueia os produtos, compara o resumo e reserva cada linha.
await transaction.Commit(order, cart, ct);
```

O bloqueio por comprador usa a mesma chave `buyer:` das alterações no carrinho. Entre compradores diferentes, o PostgreSQL coordena os bloqueios das linhas de produto. Ao acrescentar uma operação que altera vários produtos, mantenha a mesma ordem de IDs para reduzir a chance de deadlock.

Quando todos os produtos passam, `Commit` adiciona o pedido, remove o carrinho e chama `SaveChangesAsync`. O commit torna as alterações visíveis juntas. Se a segunda reserva falhar após a primeira já ter alterado o saldo, a saída de `await using` descarta a transação sem commit. A tentativa tem um `requestId` desde já. No capítulo seguinte vamos usá-lo para retomar o checkout pela interface.

## Compile e teste o fluxo completo

```bash
shop_sdk dotnet restore Shop.slnx --force-evaluate
shop_sdk dotnet restore Shop.slnx --locked-mode
shop_sdk dotnet test Shop.slnx --no-restore
shop_refresh
bash scripts/test-checkout.sh
```

Os novos projetos entram na solução e no cache de restore do Dockerfile. Guarde os lockfiles que o NuGet atualizou. O contrato passa a incluir `POST /api/orders`. A interface de entrega será introduzida depois que tivermos confirmado a regra no banco.

## Exercícios

### 1. Faça duas sessões disputarem a mesma unidade

Leia `tests/e2e/chapter14.spec.ts`. O script prepara três produtos exclusivos do exercício e abre dois contextos de navegação, cada um com sua conta confirmada pelo Mailpit. As duas contas colocam o mesmo produto no carrinho e o teste dispara os dois checkouts juntos. Observe um `200`, um `409`, saldo zero e nenhum pedido para quem perdeu. O vencedor pode variar. A quantidade de pedidos aceitos é a propriedade que o teste precisa preservar.

### 2. Force a segunda linha a falhar

No mesmo cenário, uma conta monta um carrinho com dois produtos. A outra reserva o segundo produto antes de o checkout ser enviado. Pela ordem dos IDs, o checkout tenta a primeira baixa antes da indisponibilidade. O teste verifica que a primeira unidade volta ao saldo, o pedido não aparece e o carrinho mantém as duas linhas. O teste unitário `AnUnavailableItemDisposesTheTransactionWithoutCommitting` verifica a decisão de não chamar `Commit`. O exercício com PostgreSQL comprova o rollback real.

### 3. Transporte a regra para outro recurso

Desenhe a reserva de duas salas para um evento. Qual consulta da interface seria apenas indicativa? Onde o servidor confirmaria que as duas salas continuam livres? Como você verificaria que a primeira sala ficou disponível se a segunda foi tomada? O resultado esperado inclui o estado final do banco e o registro da reserva, da mesma forma que os testes deste capítulo verificam estoque e pedidos.

## Confira e guarde

O script oculta os produtos de exercício depois da execução e conserva os pedidos que registram o que aconteceu. Rode-o no banco de demonstração. Guarde o contrato e o cliente gerado antes de seguir. O próximo capítulo vai tratar a situação em que o servidor gravou o pedido, mas a pessoa não recebeu a resposta.

[Voltar ao capítulo 13](13%20-%20Pedido%20e%20preco%20da%20compra.md) · [Sumário](Sum%C3%A1rio.md) · [Próximo capítulo · Recuperação da tentativa](15%20-%20Recuperacao%20da%20tentativa.md)
