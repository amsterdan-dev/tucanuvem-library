# 13. O pedido guarda o preço da compra

## Mapa do capítulo

- Separar o preço atual do catálogo do valor combinado em uma compra.
- Modelar pedido e linhas de pedido no domínio e gravar o histórico com EF Core.
- Definir os estados do pedido e o que precisa ser verdadeiro ao mudá-los.
- Rodar a migration e provar com xUnit que uma mudança no catálogo deixa intacto o total do pedido.

## Decida quais fatos precisam sobreviver

Ana coloca duas canecas de US$ 8,50 no carrinho. Ao abrir o carrinho de novo, ela vê os preços atuais, pois o carrinho é uma intenção de compra. Depois que a loja aceita um pedido com duas canecas por US$ 8,50 cada, ela precisa conseguir explicar aquele total amanhã, mesmo que o catálogo passe a cobrar US$ 10. Também precisa conseguir reproduzir o nome que apareceu no pedido se o produto for renomeado. Guardar só o ID e consultar o catálogo sempre que mostrar o pedido mudaria o conteúdo histórico.

Vamos persistir o ID de referência, o nome, o preço unitário e a quantidade em cada linha. Chamamos essa cópia dos dados relevantes de **snapshot**. O pedido ainda guarda quem comprou, o endereço aceito, a data e a moeda. Em outro domínio, uma matrícula pode guardar o valor do plano contratado ou uma reserva pode guardar o horário aceito naquela operação. Pergunte o que a equipe vai precisar provar sobre a decisão quando os dados de origem mudarem.

Continuamos na loja do capítulo 12. Os anexos do livro são incrementais e podem ser aplicados em sequência ao mesmo banco. Neste primeiro passo temos o modelo, as tabelas e a leitura de pedidos. O checkout começa a gravar no próximo capítulo. [Arquivos do capítulo 13](arquivos/eshop-capitulo-13.tar.gz)

```bash
archive="$HOME/Downloads/eshop-capitulo-13.tar.gz"
./m listar "$archive"
./m aplicar "$archive"
```

Rode os comandos na raiz da loja. Preserve o `.env` e o volume da sua sequência, pois seus IDs de migration foram gerados ao longo dos capítulos.

## Modele um preço que pertence a uma linha

O arquivo `src/Shop.Domain/Ordering/Order.cs` acrescenta `Order` e `OrderLine` ao projeto de domínio. `Cart.cs` continua guardando o carrinho. `OrderLine.UnitPrice` é um `decimal` em C#, mapeado como `numeric(12,2)` no PostgreSQL. A linha usa `init` nos valores que registram o momento da compra. O total vem das linhas do pedido e é calculado na leitura.

```csharp
public decimal Total => Items.Sum(item => item.UnitPrice * item.Quantity);
```

No próximo capítulo, o cliente enviará o endereço, a chave da tentativa e os itens, as quantidades e os preços que a pessoa viu no resumo. Esses valores servem para comparar o que foi exibido com o carrinho e o catálogo do servidor. O pedido guarda os valores conferidos pelo backend. O carrinho e a compra usam a moeda do laboratório definida em `Order.CheckoutCurrency`. A projeção `OrderView.From` transforma o pedido em uma resposta HTTP sem consultar os preços atuais do catálogo.

O enum tem três estados, `AwaitingPayment`, `Paid` e `Cancelled`. A criação começa em `AwaitingPayment`, o primeiro valor do enum. `MarkPaid` recusa um pedido cancelado, e `Cancel` recusa um pedido pago. Repetir o estado final pode devolver sucesso com o mesmo estado. Gravar os efeitos associados, como liberar estoque, exigirá uma verificação adicional na operação transacional. O capítulo 16 vai ligar os estados do domínio às escritas.

## Faça o banco contar a mesma história

No `ShopDb`, `Orders` é o ponto de partida para consultas. `OwnsMany` mapeia as linhas para `order_lines` e usa `(OrderId, ProductId)` como chave. Cada produto tem uma linha consolidada. Guardamos `ProductId` como referência histórica, sem depender de consultar a tabela de produtos para exibir o pedido.

| Decisão de persistência | Motivo |
| --- | --- |
| Índice único em `(BuyerId, RequestId)` | A mesma tentativa só pode virar um pedido para aquele comprador. O capítulo 15 vai usar essa chave para recuperar o resultado. |
| Índice em `(BuyerId, PlacedAt)` | A leitura dos pedidos de uma conta filtra pelo comprador e ordena por data. |
| `Status` como texto e token de concorrência | O valor legível fica no banco e o EF Core pode detectar uma mudança de estado entre a leitura e a escrita. Renomear valores do enum exigiria planejar os dados existentes. |
| `Total` calculado e ignorado no mapeamento | As linhas são a fonte do total nesta etapa. Não precisamos manter um segundo valor sincronizado. |

`GET /api/orders` lista até 50 pedidos recentes do comprador autenticado. `GET /api/orders/{id}` também filtra por esse comprador e só então procura o pedido. O comprador vem do cookie validado pelo servidor. Um pedido alheio não fica acessível só porque o identificador é conhecido. A ordem dos serviços envolve as mesmas migrations do catálogo, do carrinho e das contas, seguidas da nova `Orders`. [Migrations no EF Core](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/)

## Exercícios

### 1. Prove a estabilidade do preço no domínio

```bash
./m dotnet restore Shop.slnx --locked-mode
./m dotnet test Shop.slnx --no-restore
```

Em `tests/Shop.Tests/OrderTests.cs`, o primeiro teste soma duas canecas de `8.50m` e uma camiseta de `12m` para obter `29m`. Ele também copia o nome e o preço de um produto para outro pedido, altera o catálogo e confirma que as duas unidades continuam valendo `17m` naquele pedido. O outro teste verifica as transições terminais. A suíte ganha dois testes de pedidos. Você verá três casos aprovados se manteve só o teste inicial de estoque, ou nove se também manteve a tabela de casos do capítulo 3. Antes de prosseguir, explique qual teste precisaria mudar se a loja passasse a registrar desconto por linha.

Compare o segundo pedido de `TotalUsesSnapshotPrices` com uma consulta que recalculasse o valor usando o catálogo de hoje.

| Origem do preço | Preço de uma caneca | Duas unidades |
| --- | --- | --- |
| Linha salva no pedido | US$ 8,50 | US$ 17,00 |
| Catálogo depois da edição do teste | US$ 99,00 | US$ 198,00 |

Se uma consulta juntasse o pedido ao produto apenas para buscar o preço, a compra de ontem encareceria US$ 181,00 sem que Ana comprasse nada. Leia a expressão de `Total`. De qual objeto vêm `Quantity` e `UnitPrice`? Compare com a soma do carrinho no capítulo 9. O carrinho acompanha o preço atual e o pedido preserva o que a pessoa aceitou.

### 2. Gere e aplique a migration `Orders`

```bash
./m shell -ec 'dotnet tool restore
  dotnet ef migrations add Orders --project src/Shop.Api --output-dir Persistence/Migrations'
./m refresh
docker compose exec -T database psql -U shop -d eshop -v ON_ERROR_STOP=1 <<'SQL'
SELECT "MigrationId" FROM "__EFMigrationsHistory" ORDER BY "MigrationId";
SELECT count(*) AS pedidos FROM orders;
SQL
```

Gere a migration uma vez na sua trilha. Na migration gerada, procure as duas tabelas e a chave única da tentativa. O histórico termina em `Orders`, e a contagem inicial é zero na primeira passagem por este capítulo. O carrinho continua funcionando. A nova leitura pede login e só devolve dados da própria conta. A verificação de preço com uma compra de verdade virá depois que a reserva estiver ligada ao checkout.

## Confira e guarde

Guarde `Orders`, o snapshot, o contrato e o cliente atualizados. O próximo capítulo vai dar ao servidor a responsabilidade de criar o pedido, reservar todos os produtos e consumir o carrinho de uma vez.

[Voltar ao capítulo 12](12%20-%20Administracao%20com%20MFA.md) · [Sumário](Sum%C3%A1rio.md) · [Próximo capítulo · Checkout e reserva atômica](14%20-%20Checkout%20e%20reserva%20atomica.md)
