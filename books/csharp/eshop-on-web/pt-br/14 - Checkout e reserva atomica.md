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
./m listar "$archive"
./m aplicar "$archive"
```

| Peça | O que ela decide |
| --- | --- |
| `Shop.Application/Checkout/PlaceOrder.cs` | Valida e normaliza a entrega, procura uma tentativa anterior, carrega o carrinho, compara o resumo confirmado e só então reserva e monta o pedido. |
| `Shop.Application/Checkout/CheckoutStore.cs` | Declara o contrato de que o caso de uso precisa para trabalhar com uma transação. |
| `Shop.Api/Persistence/CheckoutStore.cs` | Implementa a transação, o bloqueio do carrinho, os bloqueios dos produtos e a gravação com EF Core. |
| `Shop.Api/Catalog/CatalogStock.cs` | Altera o saldo e a revisão do produto no banco. |
| `Shop.Api/Ordering/CheckoutEndpoints.cs` | Lê o comprador da sessão, chama o caso de uso e converte o resultado para HTTP. |

`Shop.Application` referencia `Shop.Domain`. Ele conhece uma interface de persistência que fala a linguagem do checkout, com operações como `Reserve` e `Commit`. A API injeta a implementação que conhece o EF Core. Isso permite testar a ordem das decisões sem subir o banco, enquanto o teste integrado verifica as garantias que dependem do PostgreSQL. A separação funciona também num backend de agenda. Um caso de uso descreve as condições para confirmar a reserva, e o adaptador concretiza o bloqueio ou a constraint no armazenamento escolhido.

Por que manter essas responsabilidades juntas na mesma aplicação? Para aceitar um pedido, a loja precisa gravar as linhas, descontar o saldo e retirar o carrinho. As três mudanças podem participar da mesma transação. O código do catálogo decide como alterar o produto e o código de pedidos decide quando a compra está completa. Essa combinação de responsabilidades separadas em uma aplicação implantada como uma unidade é a ideia de um **monólito modular**.

Se o estoque pertencesse a outro serviço com banco próprio, desfazer a transação de pedidos já não bastaria para devolver a caneca. Teríamos de combinar como pedir a reserva, como reconhecê-la numa repetição e como liberá-la quando a gravação do pedido falhasse. Aqui as duas áreas ainda podem mudar juntas. Vamos aproveitar essa possibilidade e testar o que ela garante.

## Confira o resumo e reserve na mesma transação

Ana viu a caneca a US$ 8,50. Se o preço subir a US$ 10 enquanto ela preenche o endereço, a loja deve mostrar o novo total antes de criar o pedido. O mesmo vale se o carrinho mudou em outra aba, mesmo quando o total ficou igual. Por isso `POST /api/orders` recebe `confirmedItems` com `productId`, `quantity`, `unitPrice` e, quando informado, `name` de cada linha exibida. O preço enviado representa o que foi visto. O preço que vai para o pedido vem do catálogo.

O adaptador adquire o bloqueio do carrinho do comprador. Na mesma transação, lê os produtos por ordem de ID usando `FOR UPDATE`. Assim a comparação usa os preços e as quantidades atuais, e outra escrita nos produtos precisa esperar até o fim dessa transação. Ordenar os IDs também evita que dois checkouts bloqueiem os mesmos produtos em ordens opostas.

```sql
SELECT * FROM products
WHERE "Id" = ANY (@productIds)
ORDER BY "Id"
FOR UPDATE;
```

Após preparar a lista com os valores do servidor, `PlaceOrder` compara cada item, quantidade, preço unitário e o nome recebido. Para manter a compatibilidade com clientes que omitem o nome, só confere o texto quando ele vem preenchido com um valor diferente de `null`. Se encontrar uma diferença, retorna `409` com `summary` contendo as linhas e o total atuais. O resultado também pode trazer um resumo vazio se o carrinho foi esvaziado. A transação termina sem gravar pedido ou baixar estoque. Os demais conflitos de checkout, como indisponibilidade de estoque, vêm com `summary` nulo. No capítulo 15 a interface vai tratar os dois resultados.

## Faça o saldo decidir dentro da escrita

Imagine primeiro uma versão que apenas consultasse o saldo, sem bloquear a linha. Ana e Bruno poderiam ler “uma disponível” e decidir, separadamente, que há produto para os dois. Baixar o saldo sem voltar a conferi-lo daria à loja duas promessas para uma caneca.

**Tente antes de ler o SQL.** Em `src/Shop.Api/Catalog/CatalogStock.cs`, esconda o corpo de `Reserve`. Escreva o filtro para uma única alteração. O produto deve ser o escolhido, estar à venda e ter saldo para a quantidade inteira. Qual resultado do banco você usaria para responder `true`? Imagine um comando válido que não encontrou a linha.

O Balcão usa duas proteções. A leitura anterior já reservou a vez de conferir o produto. A escrita ainda precisa decidir se pode descontar a quantidade. Compare seu filtro com a intenção do comando enviado pelo EF Core.

```sql
UPDATE products
SET "Available" = "Available" - @quantity, "Revision" = @revision
WHERE "Id" = @productId AND "Active" AND "Available" >= @quantity;
```

### Onde ficou a regra da última unidade?

Volte a `Product.CanReserve`, do capítulo 3. Procure as chamadas desse método em `src` e em `tests`. Se você trocar o limite inclusivo por um limite estrito, qual teste falha? A última caneca deixará de ser vendida pela API?

O teste do produto detecta a troca. A reserva real aplica a condição no banco. Em `Shopping.cs`, o carrinho consulta a disponibilidade e a atividade do produto. A tabela de linhas impede quantidades menores que um e `PlaceOrder` também valida a quantidade confirmada. Releia o `WHERE` acima e localize as duas condições que ainda precisam valer no instante da baixa. Alterar só o método do capítulo 3 deixa essa escrita intacta. Guarde essa diferença ao comparar o teste de domínio com a disputa de duas compras.

### Em que momento Bruno espera?

![A compra de Bruno espera na leitura da caneca. Quando Ana confirma, o saldo é zero e a tentativa de Bruno recebe 409.](imagens/reserva.png)

Cada pessoa tem um carrinho. O que elas disputam é a linha da caneca em `products`. Siga uma ordem possível com preço e quantidade do resumo inalterados.

1. `LockProducts` chega primeiro para Ana. Se Bruno chegar agora, o `FOR UPDATE` da leitura de Bruno já precisa esperar. O saldo ainda pode ser um.
2. Ana confere o resumo. Seu `UPDATE` altera uma linha e deixa o saldo em zero. Quando a transação confirma o pedido, libera a linha.
3. A leitura de Bruno prossegue e encontra zero. O preço ainda confere. Ao tentar tirar uma unidade, `Available >= 1` falha. O banco altera zero linhas e a loja devolve `409`, preservando o carrinho de Bruno.

**Mude uma decisão.** E se Ana precisasse também de uma camiseta e a reserva dela falhasse? Preveja o saldo que Bruno encontraria antes de seguir.

| Fim da compra de Ana | Saldo que Bruno lê | Linhas que Bruno altera | Saldo final |
| --- | --- | --- | --- |
| Pedido confirmado | 0 | 0 | 0 |
| Baixa desfeita | 1 | 1 | 0 |

O saldo final é o mesmo. Para saber quem levou a caneca, precisamos olhar os pedidos. Para descobrir onde uma sessão esperou, teríamos de observar os bloqueios durante a execução. O teste ao fim da aula verifica o resultado da disputa. A ordem acima vem da leitura do código no isolamento padrão do PostgreSQL, `Read Committed`. [Isolamento no PostgreSQL](https://www.postgresql.org/docs/18/transaction-iso.html#XACT-READ-COMMITTED)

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
./m dotnet restore Shop.slnx --force-evaluate
./m dotnet restore Shop.slnx --locked-mode
./m dotnet test Shop.slnx --no-restore
./m refresh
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

## O teste percebe uma resposta otimista demais?

Em `CatalogStock.Reserve`, troque temporariamente `return affected == 1;` por `return true;`. O banco continua impedindo uma baixa impossível. A aplicação, porém, passa a acreditar que toda tentativa funcionou. Rode os testes de `PlaceOrder` e, em seguida, reconstrua a API com `./m refresh` e execute `bash scripts/test-checkout.sh`. Procure a diferença entre a dupla de respostas esperada e a observada. Restaure a comparação, reconstrua e repita o ensaio até conferir também o saldo e as duas linhas que ficaram no carrinho.

## Confira e guarde

O script oculta os produtos de exercício depois da execução e conserva os pedidos que registram o que aconteceu. Rode-o no banco de demonstração. Guarde o contrato e o cliente gerado antes de seguir. O próximo capítulo vai tratar a situação em que o servidor gravou o pedido, mas a pessoa não recebeu a resposta.

[Voltar ao capítulo 13](13%20-%20Pedido%20e%20preco%20da%20compra.md) · [Sumário](Sum%C3%A1rio.md) · [Próximo capítulo · Recuperação da tentativa](15%20-%20Recuperacao%20da%20tentativa.md)
