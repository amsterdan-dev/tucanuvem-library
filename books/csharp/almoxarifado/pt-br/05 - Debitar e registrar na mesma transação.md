# 5. Debitar e registrar na mesma transação

Uma segunda remessa chega ao almoxarifado. Agora há duas unidades. Lia quer uma, Mauro quer outra e os dois viram o mesmo saldo inicial. Se a primeira retirada mudar a versão de toda a linha, a segunda precisa mesmo ser recusada?

A regra comercial aceita as duas saídas, desde que a subtração considere o saldo existente **na hora de gravar**. No capítulo anterior protegemos a versão que o EF leu dentro da operação de retirada. Neste vamos proteger diretamente a quantidade que resta.

## Coloque a conta no banco

Escreva no papel a diferença entre os dois comandos. Considere que os parâmetros de quantidade e identidade já foram validados.

```sql
UPDATE parts SET balance = @calculado WHERE id = @id AND xmin = @versao;

UPDATE parts SET balance = balance - @quantidade
WHERE id = @id AND balance >= @quantidade;
```

O primeiro atribui um resultado calculado no cliente e exige a versão conhecida. No segundo, a expressão à direita usa o saldo da linha que o banco pode modificar. Se duas escritas disputarem a mesma unidade em `Read Committed`, uma pode aguardar a outra. Depois da confirmação, o PostgreSQL [reavalia a condição sobre a linha atualizada](https://www.postgresql.org/docs/18/transaction-iso.html#XACT-READ-COMMITTED). Com zero, uma retirada de uma unidade já não atende ao predicado.

Para expressar isso com EF Core vamos usar `ExecuteUpdateAsync`. A chamada envia o comando de imediato e devolve a quantidade de linhas afetadas. Nenhuma linha significa recusa. O ID é chave primária, portanto no máximo uma linha pode ser modificada.

## Encontre a falha entre dois comandos

A baixa precisa produzir também o comprovante. Desenhe a sequência antes de codificar.

```text
abrir transação
  subtrair se houver saldo
  se nenhuma linha mudou, sair
  preparar comprovante
  salvar comprovante
confirmar transação
```

A atualização imediata e `SaveChangesAsync` são duas chamadas. A transação automática do salvamento começa tarde demais para abranger uma subtração já executada. Esse é o motivo para abrir uma transação explícita. Veja [como ExecuteUpdate interage com o rastreamento e as transações](https://learn.microsoft.com/en-us/ef/core/saving/execute-insert-update-delete).

**Arquivo `src/Estoque/StockLedger.cs`**

```csharp
using Microsoft.EntityFrameworkCore;
using Npgsql;

sealed class StockLedger(Inventory db)
{
    public async Task<bool> Withdraw(int id, Order order, CancellationToken ct)
    {
        if (order.Quantity <= 0 || order.Operation == Guid.Empty)
            throw new ArgumentException("Pedido inválido.", nameof(order));

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var affected = await db.Parts
            .Where(p => p.Id == id && p.Balance >= order.Quantity)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(p => p.Balance, p => p.Balance - order.Quantity), ct);
        if (affected == 0) return false;

        db.Withdrawals.Add(new Withdrawal
        {
            PartId = id, Operation = order.Operation, Quantity = order.Quantity
        });
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "ux_operation" })
        {
            return false;
        }

        await tx.CommitAsync(ct);
        return true;
    }

    public static async Task<IResult> Take(int id, Order order, StockLedger ledger, CancellationToken ct)
    {
        if (order.Quantity <= 0 || order.Operation == Guid.Empty) return Results.BadRequest();
        return await ledger.Withdraw(id, order, ct) ? Results.NoContent() : Results.Conflict();
    }
}
```

`StockLedger` é um repositório específico para essa operação de estoque. O método recebe uma intenção completa e devolve se foi possível confirmá-la. O adaptador estático `Take` traduz para HTTP. A leitura do cadastro continua usando `Inventory` diretamente. Uma interface genérica com `Get` e `Update` isolados deixaria a cargo de todo chamador lembrar da condição e do comprovante.

`await using` garante o descarte da transação nas saídas antecipadas. Sem `CommitAsync` ela não deve conservar a baixa. Se duas operações usarem a mesma identificação, o índice único pode recusar o comprovante depois de a peça ser debitada. Vamos explorar justamente essa ordem. Falhas diferentes continuam subindo. Se a conexão cair durante a confirmação, o cliente pode ter de consultar o resultado antes de tentar outra vez.

## Mantenha os dois caminhos comparáveis

Vamos expor uma segunda rota didática e registrar o repositório no mesmo escopo do contexto.

**Em `src/Estoque/Program.cs`, substitua**

```csharp
builder.Services.AddDbContext<Inventory>(o => o.UseNpgsql(connection));
var app = builder.Build();
```

**Por**

```csharp
builder.Services.AddDbContext<Inventory>(o => o.UseNpgsql(connection));
builder.Services.AddScoped<StockLedger>();
var app = builder.Build();
```

**Em `src/Estoque/Program.cs`, substitua**

```csharp
app.MapPost("/pecas/{id:int}/retiradas", Debits.Take);
if (app.Environment.IsDevelopment() && app.Configuration["Experimento"] == "disputa")
{
    await Race.Run(app.Services);
    return;
```

**Por**

```csharp
app.MapPost("/pecas/{id:int}/retiradas", Debits.Take);
app.MapPost("/pecas/{id:int}/baixas", StockLedger.Take);
if (app.Environment.IsDevelopment() && app.Configuration["Experimento"] == "disputa")
{
    await Race.Run(app.Services, direct: false);
    await Race.Run(app.Services, direct: true);
    return;
```

| Rota | Condição principal | Quando o ID é desconhecido |
| --- | --- | --- |
| `POST /pecas/{id}/retiradas` | A versão lida ainda é a mesma | A leitura anterior permite `404` |
| `POST /pecas/{id}/baixas` | Existe a peça com saldo suficiente | Zero linhas vira `409` |

A segunda resposta sacrifica precisão. Uma leitura adicional pode explicar o estado observado depois, mas entre esse diagnóstico e a tentativa algo pode mudar. Uma API pública precisaria escolher a semântica prometida ao consumidor. Mantemos as duas rotas aqui para poder comparar os custos.

## Repita a disputa sem mudar o ponto de partida

**Em `src/Estoque/Race.cs`, substitua**

```csharp
{
    public static async Task Run(IServiceProvider services)
    {
```

**Por**

```csharp
{
    public static async Task Run(IServiceProvider services, bool direct)
    {
```

**Em `src/Estoque/Race.cs`, substitua**

```csharp
        Debits.Prepare(a, reads[0], new Order(Guid.NewGuid(), 1));
        Debits.Prepare(b, reads[1], new Order(Guid.NewGuid(), 1));
        a.ChangeTracker.DetectChanges();
        Console.WriteLine($"Antes de salvar: {a.Entry(reads[0]).State}");
        var accepted = await Task.WhenAll(
            Debits.Save(a, CancellationToken.None),
            Debits.Save(b, CancellationToken.None));
```

**Por**

```csharp
        var lia = new Order(Guid.NewGuid(), 1);
        var mauro = new Order(Guid.NewGuid(), 1);
        bool[] accepted;
        if (direct)
        {
            Console.WriteLine("Atualização condicional");
            var first = left.ServiceProvider.GetRequiredService<StockLedger>();
            var second = right.ServiceProvider.GetRequiredService<StockLedger>();
            accepted = await Task.WhenAll(
                first.Withdraw(part.Id, lia, CancellationToken.None),
                second.Withdraw(part.Id, mauro, CancellationToken.None));
            var tracked = await a.Parts.FindAsync(part.Id);
            Console.WriteLine($"Saldo rastreado={tracked!.Balance}");
        }
        else
        {
            Console.WriteLine("Versão original");
            Debits.Prepare(a, reads[0], lia);
            Debits.Prepare(b, reads[1], mauro);
            accepted = await Task.WhenAll(
                Debits.Save(a, CancellationToken.None),
                Debits.Save(b, CancellationToken.None));
        }
```

## A quem pertence o comprovante?

Faça uma previsão que o saldo sozinho não permite conferir. Lia e Mauro pediram uma unidade cada. Lia ouviu “sim”. Se o histórico trouxer a operação de Mauro, quantas unidades sobraram? Quantas retiradas o banco vai contar?

`Task.WhenAll` devolve os resultados na ordem dos pedidos que passamos para ele. Assim, a posição zero corresponde a Lia mesmo se Mauro terminar primeiro. Guardamos os dois números de operação antes de começar. Agora compare a única saída persistida com a operação que recebeu o aceite. A contagem de aceites continua indispensável. Se ambos ou nenhum recebessem um sim, escolher um vencedor pela primeira posição seria enganoso.

**Em `src/Estoque/Race.cs`, substitua**

```csharp
        var ok = accepted.Count(v => v);
```

**Por**

```csharp
        var ok = accepted.Count(v => v);
        var stored = await seed.Withdrawals.Where(w => w.PartId == part.Id)
            .Select(w => w.Operation).SingleAsync();
        var winner = accepted[0] ? lia : mauro;
        if (stored != winner.Operation)
            throw new Exception("O comprovante não pertence à operação aceita.");
```

**Prova contrária.** Inverta `lia` e `mauro` só na linha que escolhe o vencedor esperado. Os dois pedidos ainda disputam a última unidade, mas o teste passa a exigir o número da operação recusada. Execute a disputa com a mudança depois da rodada normal. Procure a mensagem sobre o comprovante, restaure a linha e rode outra vez. A inversão permite ver um erro que a soma e a contagem aceitariam.

Cada passagem cria uma peça nova com uma unidade. Na segunda, as leituras continuam servindo de barreira. O repositório executa a operação sem depender dos objetos lidos. Antes de rodar, preveja o resultado de `FindAsync` no contexto de Lia.

```bash
# Máquina
./m build -warnaserror
./m race
```

A disputa automática ainda usa **uma** unidade para confrontar as duas estratégias no limite do estoque. Volte às duas unidades da abertura e preveja o resultado com pedidos distintos. Se os dois contextos do EF já leram a mesma versão antes de qualquer escrita e cada operador quer uma unidade, a primeira escrita muda a versão. A outra falha no caminho que compara a versão, mesmo sobrando uma unidade. Na baixa direta, depois de esperar pela primeira escrita, o segundo comando ainda encontra saldo suficiente. As duas retiradas podem ser confirmadas.

**E se os dois viram saldo dois na tela, mas o segundo POST só começou depois que o primeiro terminou?** O GET devolve `PartView` sem versão. O pedido leva a chave e a quantidade. Em `Debits.Take`, cada POST faz sua própria leitura. Nesse caso, o segundo contexto já lê saldo um e a versão nova. As duas retiradas podem passar até no caminho rastreado. A barreira da disputa sincroniza as leituras dos contextos, não as telas dos operadores.

Espere duas ocorrências de `Aceitas=1 saldo=0 retiradas=1 total=1`. Entre elas procure `Saldo rastreado=1`. Parece uma contradição. O contexto de Lia já rastreava a entidade com saldo um e o `FindAsync` pôde devolvê-la sem consultar a base. `ExecuteUpdateAsync` não atualizou essa cópia. A projeção posterior leu o zero persistido.

Quando outro comando alterar fora do rastreamento uma linha que você já carregou, escolha entre reler explicitamente, usar um novo contexto ou organizar o trabalho para que os dois caminhos não se misturem. Limpar o rastreador também descarta a ligação com alterações ainda não salvas.

## Recuse o recibo depois da baixa

Em A use `./m run`. Em B abra `./m shell`. Crie uma peça com **três** unidades. Com apenas uma, a nova tentativa poderia parar por falta de saldo e o teste nunca alcançaria o erro de unicidade.

```bash
# dev B
base=http://127.0.0.1:5096
codigo=$(cat /proc/sys/kernel/random/uuid)
dados=$(jq -nc --arg c "$codigo" '{code:$c,balance:3}')
id=$(curl -fsS "$base/pecas" --json "$dados" | jq -er .id)
op=$(cat /proc/sys/kernel/random/uuid)
pedido=$(jq -nc --arg op "$op" '{operation:$op,quantity:1}')
curl -i "$base/pecas/$id/baixas" --json "$pedido"
curl -i "$base/pecas/$id/baixas" --json "$pedido"
curl -fsS "$base/pecas/$id" | jq .
echo "$id"
```

`jq -n` cria o objeto sem ler a entrada e `-c` entrega uma linha compacta. `--arg` passa o valor como texto. A primeira resposta deve ser `204` e a segunda `409`. O log pode registrar a tentativa recusada pelo índice. Verifique o saldo dois e anote o ID. Deixe B aberto para conservar o ID e a URL. Em A, pare a API com Ctrl+C. Na máquina, em A, substitua o valor de exemplo pelo ID impresso em B, usando somente os dígitos.

```bash
# Máquina
id=7
./m sql -v item="$id" <<'SQL'
SELECT p.balance,count(w.id),sum(w.quantity)
FROM parts p LEFT JOIN withdrawals w ON w.part_id=p.id
WHERE p.id=:'item'::integer GROUP BY p.id;
SQL
```

Procure `2 | 1 | 1`. Se encontrar `1 | 1 | 1`, uma unidade saiu sem comprovante. O delimitador entre aspas impede o shell de expandir o SQL. O `psql` recebe o ID por `-v`, trata-o como um literal no ponto marcado e a conversão pede um inteiro. Na aplicação sempre envie os dados como parâmetros, como fez a tradução do LINQ.

## Exercício · A peça que sobrou

Reinicie a API com `./m run` em A. No mesmo Bash de B, crie outro `op`, reconstrua `pedido` com quantidade dois e envie uma vez pela rota de baixas. Depois use uma nova operação de uma unidade. Preveja os dois status e o histórico.

**Resposta comentada.** A primeira operação consome as duas unidades e devolve `204`. A última encontra saldo insuficiente e devolve `409`. O saldo deve ser zero. Há dois comprovantes válidos, mas a soma das quantidades é três. Pare a API em A e repita ali a consulta SQL com o ID que anotou. Espere `0 | 2 | 3`. Digite `exit` em B para voltar à máquina. O relatório do próximo capítulo terá de distinguir contar linhas de somar unidades.

**A seguir** · [O preço de cem linhas](06%20-%20O%20pre%C3%A7o%20de%20cem%20linhas.md)
