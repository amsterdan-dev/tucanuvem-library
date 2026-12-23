# 12. O pedido que perdeu a resposta

O balcão imprimiu “tempo esgotado”. Lia não sabe se entrega o anel. O estoque ainda tem outra unidade, portanto repetir a baixa com uma chave nova pode funcionar duas vezes. Repetir a chave antiga em `/baixas` produz um conflito. O conflito, sozinho, não informa ao cliente o que aconteceu com o pedido original.

**O que seria suficiente para liberar a entrega?** Lia quer rever o comprovante com a mesma operação, a mesma peça e a mesma quantidade. O saldo atual pode ter mudado por outros motivos.

## Defina o que uma repetição significa

Vamos preservar os contratos antigos e abrir `POST /pecas/{id}/pedidos`. O cliente gera um UUID para a intenção, guarda-o antes do primeiro envio e reutiliza aquele valor quando a resposta se perde. Um pedido deliberadamente novo recebe outra chave.

| Situação | Resposta |
| --- | --- |
| Primeira baixa aceita | 200 e comprovante |
| Mesma chave e mesmos valores já confirmados | 200 e o mesmo comprovante |
| Chave usada com outra peça ou quantidade | 409 |
| Sem comprovante e sem saldo suficiente ou peça ausente | 409 |
| Identificador não positivo, chave vazia ou quantidade não positiva | 400 |

Não vamos gravar mais uma tabela. O registro de `withdrawals` já contém o resultado estável que prometemos devolver. A operação é única em todo o histórico, inclusive nas duas rotas anteriores. Essa escolha define um único espaço de chaves para o laboratório.

**Arquivo `src/Estoque/Receipts.cs`**

```csharp
using Microsoft.EntityFrameworkCore;

record Receipt(Guid Operation, int PartId, int Quantity);

static class Receipts
{
    public static async Task<IResult> Submit(int id, Order order, Inventory db,
        StockLedger ledger, CancellationToken ct)
    {
        if (id <= 0 || order.Operation == Guid.Empty || order.Quantity <= 0)
            return Results.BadRequest();

        var intent = new Receipt(order.Operation, id, order.Quantity);
        var previous = await Find(db, order.Operation, ct);
        if (previous is not null) return Match(previous, intent);
        if (await ledger.Withdraw(id, order, ct)) return Results.Ok(intent);

        // Outra transação pode ter confirmado a operação depois da consulta inicial.
        var saved = await Find(db, order.Operation, ct);
        return saved is null ? Results.Conflict() : Match(saved, intent);
    }

    private static IResult Match(Receipt saved, Receipt intent) =>
        saved == intent ? Results.Ok(saved) : Results.Conflict();

    private static Task<Receipt?> Find(Inventory db, Guid key, CancellationToken ct) =>
        db.Withdrawals.Where(w => w.Operation == key)
            .Select(w => new Receipt(w.Operation, w.PartId, w.Quantity))
            .SingleOrDefaultAsync(ct);
}
```

`Receipt` é um `record`. A igualdade inclui os três campos. Se o comprovante existir, a resposta independe de quanto sobrou na prateleira. Se for diferente, o cliente precisa resolver a colisão de intenções.

**Em `src/Estoque/Program.cs`, substitua**

```csharp
}
app.Run();
```

**Por**

```csharp
}
app.MapPost("/pecas/{id:int}/pedidos", Receipts.Submit);
app.Run();
```

## Encontre o intervalo desprotegido

Imagine dois pedidos com a mesma chave e saldo inicial dois.

1. A e B consultam o histórico. Ambos encontram a consulta vazia.
2. A debita uma unidade, registra a chave e confirma.
3. B ainda pode debitar outra unidade dentro da própria transação. Ao gravar o segundo comprovante, esbarra em `ux_operation`.
4. `StockLedger.Withdraw` reconhece essa violação específica e sai sem confirmar. Ao descartar a transação, desfaz também o débito de B.
5. B consulta novamente, encontra o registro de A e responde com o mesmo comprovante.

Se A consumir todo o saldo, B pode falhar já no `UPDATE`. A segunda leitura cobre os dois caminhos. A consulta inicial poupa trabalho em repetições comuns. A garantia contra a corrida vem da combinação entre restrição única e transação.

Um detalhe importa no EF. Após a falha de inserção a entidade pode continuar marcada para inserção no contexto. `Find` projeta os valores do banco e esse pedido termina sem outro `SaveChanges`. Se quiser continuar escrevendo depois de um conflito, reavalie o estado do contexto ou inicie outra unidade de trabalho.

## Faça o cliente insistir

Use a função `call` do teste anterior para as verificações sequenciais. Para os dois envios paralelos, guarde corpo e status em arquivos separados. Compartilhar `body` aqui introduziria uma disputa no próprio teste.

**Em `scripts/http.sh`, substitua**

```bash
echo 'OK — três movimentos em duas páginas'
```

**Por**

```bash
echo 'OK — três movimentos em duas páginas'

new=$(cat /proc/sys/kernel/random/uuid)
call 201 /pecas --json "$(jq -nc --arg c "$new" '{code:$c,balance:3}')"
target=$(jq -er .id "$dir/body")
key=$(cat /proc/sys/kernel/random/uuid)
request=$(jq -nc --arg op "$key" '{operation:$op,quantity:1}')
path="/pecas/$target/pedidos"
call 400 "$path" --json "$(jq '.operation="00000000-0000-0000-0000-000000000000"' <<<"$request")"
call 400 "$path" --json "$(jq '.quantity=0' <<<"$request")"
call 200 "/pecas/$target"
jq -e '.balance==3' "$dir/body" >/dev/null
call 200 "/pecas/$target/historico"
jq -e 'has("next") and .items==[] and .next==null' "$dir/body" >/dev/null
send() {
    curl --max-time 15 -sS -o "$dir/$1" -w '%{http_code}' "$base$path" \
        --json "$request" > "$dir/$1.code"
    local status
    status=$(cat "$dir/$1.code")
    if [[ $status != 200 ]]; then
        echo "Envio $1 em $path recebeu $status, esperava 200." >&2
        return 1
    fi
}
send a & left=$!
send b & right=$!
left_status=0
right_status=0
wait "$left" || left_status=$?
wait "$right" || right_status=$?
if (( left_status )); then exit "$left_status"; fi
if (( right_status )); then exit "$right_status"; fi
cmp "$dir/a" "$dir/b"
call 200 "$path" --json "$request"
cmp "$dir/a" "$dir/body"
jq -e --arg k "$key" --argjson t "$target" \
    '.operation==$k and .partId==$t and .quantity==1' "$dir/body" >/dev/null
call 409 "$path" --json "$(jq '.quantity=2' <<<"$request")"
call 200 "/pecas/$target"
jq -e '.balance==2' "$dir/body" >/dev/null
call 200 "/pecas/$target/historico"
jq -e --arg k "$key" '(.items|length)==1 and .items[0].operation==$k' "$dir/body" >/dev/null
# Uma peça distinta, duas operações, uma segunda via.
new=$(cat /proc/sys/kernel/random/uuid)
call 201 /pecas --json "$(jq -nc --arg c "$new" '{code:$c,balance:3}')"
item=$(jq -er .id "$dir/body")
path="/pecas/$item/pedidos"
call 409 "$path" --json "$request"
call 200 "/pecas/$item"
jq -e '.balance==3' "$dir/body" >/dev/null
call 200 "/pecas/$item/historico"
jq -e 'has("next") and .items==[] and .next==null' "$dir/body" >/dev/null
first_key=$(cat /proc/sys/kernel/random/uuid)
second_key=$(cat /proc/sys/kernel/random/uuid)
first_order=$(jq -nc --arg x "$first_key" '{operation:$x,quantity:2}')
second_order=$(jq -nc --arg x "$second_key" '{operation:$x,quantity:1}')
call 200 "$path" --json "$first_order"
jq -e --arg k "$first_key" --argjson i "$item" \
    '.operation==$k and .partId==$i and .quantity==2' "$dir/body" >/dev/null
cp "$dir/body" "$dir/first"
call 200 "/pecas/$item"
jq -e '.balance==1' "$dir/body" >/dev/null
call 200 "$path" --json "$second_order"
jq -e --arg k "$second_key" --argjson i "$item" \
    '.operation==$k and .partId==$i and .quantity==1' "$dir/body" >/dev/null
call 200 "/pecas/$item"
jq -e '.balance==0' "$dir/body" >/dev/null
call 200 "$path" --json "$first_order"
cmp "$dir/first" "$dir/body"
third_key=$(cat /proc/sys/kernel/random/uuid)
call 409 "$path" --json "$(jq -nc --arg x "$third_key" '{operation:$x,quantity:1}')"
call 200 "/pecas/$item"
jq -e '.balance==0' "$dir/body" >/dev/null
call 200 "/pecas/$item/historico"
jq -e --arg a "$first_key" --arg b "$second_key" \
    '[.items[].operation]==[$a,$b] and [.items[].quantity]==[2,1] and .next==null' \
    "$dir/body" >/dev/null
echo 'OK — recibo original recuperado com saldo zero'
echo 'OK — três confirmações, uma saída'
```

```bash
# Máquina A
./m run
```

```bash
# Máquina B
docker compose exec dev bash scripts/http.sh http://127.0.0.1:5096
```

Primeiro separe um UUID bem formado de uma operação aceitável. A sequência de zeros cabe em `Guid`, mas aqui representa o valor vazio. No segundo pedido o identificador já é válido e apenas a quantidade vale zero. Exija duas recusas com `400`, três unidades disponíveis e extrato vazio **antes** de iniciar a disputa. Se usássemos saldo zero nessa prova, uma recusa por estoque insuficiente poderia esconder a falta de validação. A chave do pedido com quantidade zero continua disponível para a primeira retirada válida.

Espere **três confirmações, uma saída**. Dois processos enviam a mesma intenção. O cliente espera pelos dois mesmo se um falhar. Assim a limpeza só remove os arquivos depois que ambos terminam e uma resposta inesperada identifica o envio e o status. Um terceiro pedido repete a operação já confirmada, como faria o cliente sem acesso à primeira resposta. `cmp` compara os corpos. A prova confere também a operação, o saldo e a quantidade de linhas do extrato. Esses envios não forçam uma ordem precisa entre as leituras e escritas dos dois processos nem derrubam a rede. A propriedade exigida vale qualquer que seja o vencedor. Pare A.

Agora varie uma coisa de cada vez. Depois da única saída ainda há duas unidades na primeira peça. Pedir duas com a chave confirmada muda a quantidade. Reenviar a chave e a quantidade original para uma peça nova com três unidades muda só a peça. Os dois pedidos devem receber `409` apesar do saldo suficiente. Se faltassem unidades, a recusa por estoque poderia esconder o erro de identificação.

Com a segunda peça ainda intacta, acompanhe os quatro envios seguintes. Ana retira duas unidades, Bruno leva a última e Ana pede a segunda via. Se o programa consultasse o saldo antes de procurar o recibo, responderia falta de estoque. Se devolvesse sempre a operação mais recente, Ana receberia o comprovante de Bruno. Confronte o resultado com `first`, com o saldo zero e com as duas linhas do histórico. O quarto envio usa uma chave nova e pede uma unidade. Sem saldo e sem recibo para essa chave, o servidor deve responder `409`. Dos quatro envios, três devolveram recibos e só dois deram origem a saídas.

## Congele esta versão da API

Daqui a dois capítulos vamos executar este programa e outro mais novo ao mesmo tempo. Precisamos guardar os binários de hoje antes de mudar o modelo. Reserve uma pasta local fora do controle de versão.

**Em `.gitignore`, substitua**

```text
/etapas/
__pycache__/
```

**Por**

```text
/etapas/
/.anterior/
__pycache__/
```

```bash
# Máquina
docker compose exec dev dotnet publish src/Estoque -c Release -o /work/.anterior
docker compose exec dev test -f /work/.anterior/Estoque.dll
```

Guarde também uma cópia dos fontes desta etapa fora da pasta do projeto. Evite copiar `.env`. Se perder a publicação, poderá montar novamente a pasta `.anterior` com esses fontes. Para isso, restaure a pasta `src` da etapa 12 em uma pasta separada como `etapas/12/src` e, na raiz da bancada, use `./m dotnet publish etapas/12/src/Estoque -c Release -o /work/.anterior`. Se já houver arquivos de outra versão em `.anterior`, mova essa pasta para fora do projeto antes de publicar.

`publish` reúne a aplicação e suas dependências. `-c Release` escolhe a configuração e `-o` fixa o destino na pasta montada. Para esta etapa, `./m dotnet publish src/Estoque -c Release -o /work/.anterior` é a forma equivalente. Escolha uma delas. **Não repita a publicação nessa pasta após mudar os fontes.** O teste de convivência perderia sua versão de controle.

## Exercício · Guarde também as recusas?

Um pedido sem estoque recebe `409`. Depois da reposição, o cliente reapresenta a mesma intenção. O resultado pode mudar?

**Resposta comentada.** Sim. Nosso comprovante representa uma retirada aceita. O sistema não gravou a recusa. Um contrato que conserve também falhas precisaria persistir a intenção, o estado e a resposta, com regras de expiração. Em um sistema com vários clientes, a chave deve ter escopo e o acesso ao comprovante precisa de autorização. Também não demonstramos entrega física única nem impressão única. A [discussão sobre confirmação incerta no EF Core](https://learn.microsoft.com/en-us/ef/core/miscellaneous/connection-resiliency#transaction-commit-failure-and-the-idempotency-issue) ajuda a separar o que se consegue verificar no banco dos efeitos fora dele.

## O comprovante antigo depois de outra baixa

O pedido A foi confirmado, mas a resposta se perdeu. O pedido B retirou outra unidade. A repetição de A pode usar o saldo atual para deduzir o que ocorreu?

**Resposta comentada.** O saldo de agora já contém o efeito de B. Procure a operação A e compare peça e quantidade. Recupere o comprovante de A e volte a consultar o extrato. Devem existir A e B, uma vez cada. Um saldo isolado não consegue identificar qual pedido foi aceito.

**A seguir** · [Uma prateleira para cada peça](13%20-%20Uma%20prateleira%20para%20cada%20pe%C3%A7a.md)
