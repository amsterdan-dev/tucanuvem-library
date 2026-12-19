# 9. O extrato que cabe em uma página

Na tela de Lia cabem duas retiradas. O banco devolve os movimentos 41 e 45 e avisa que há mais. O próximo é 59. Mauro sugere guardar 59 como ponto de partida da segunda página.

**Antes de escrever**, complete a condição `id > ___`. Se colocar 59, em qual página o operador verá esse movimento?

## Combine o significado do cursor

O cursor será o identificador da **última linha entregue**. A primeira página começa depois de zero. O cliente mantém a peça fixa e, enquanto receber `next`, envia esse valor em `after`. Para descobrir se há continuação, pedimos um item a mais. Não precisamos contar o histórico inteiro.

**Arquivo `src/Estoque/History.cs`**

```csharp
using Microsoft.EntityFrameworkCore;

record Entry(int Id, int Quantity, Guid Operation);
record Slice(Entry[] Items, int? Next);

static class History
{
    public static async Task<IResult> Read(int id, int? after, int? limit,
        Inventory db, CancellationToken ct)
    {
        if (id <= 0 || after < 0 || limit is < 1 or > 100) return Results.BadRequest();
        var size = limit ?? 20;
        var cursor = after ?? 0;
        var rows = await db.Withdrawals
            .Where(w => w.PartId == id && w.Id > cursor)
            .OrderBy(w => w.Id)
            .Select(w => new Entry(w.Id, w.Quantity, w.Operation))
            .Take(size + 1).ToArrayAsync(ct);
        return Results.Ok(new Slice(rows.Take(size).ToArray(),
            rows.Length > size ? rows[size - 1].Id : null));
    }
}
```

A consulta traz somente valores. Como nenhum objeto `Withdrawal` sai da projeção, não há uma entidade para o EF acompanhar. `ToArrayAsync` marca o limite entre o SQL e a memória. Até ali o banco pode filtrar, ordenar e limitar. Depois dali `Take(size)` separa o que cabe na resposta dentre no máximo 101 objetos.

Na primeira página do exemplo chegam 41, 45 e 59 do banco. Entregamos 41 e 45 e indicamos `next = 45`. Um pedido com `after=45` pode então devolver 59. Se houver exatamente duas linhas na última página, a ausência do terceiro elemento permite responder `next = null`.

**Em `src/Estoque/Program.cs`, substitua**

```csharp
}
app.Run();
```

**Por**

```csharp
}
app.MapGet("/pecas/{id:int}/historico", History.Read);
app.Run();
```

A rota aceita um identificador positivo e um limite de 1 a 100, com padrão 20. Uma peça positiva desconhecida e uma peça sem movimentos produzem o mesmo extrato vazio. Aqui a pergunta é quais movimentos atendem ao filtro. Se a tela precisa distinguir um cadastro inexistente, consulte o recurso da peça ou altere o contrato e meça o custo.

## Dê ao PostgreSQL a ordem que a tela pede

Imagine um fichário ordenado pela peça e, dentro dela, pelo movimento. Agora compare com um fichário ordenado só pelo número global do movimento. Quantas fichas de outras peças você poderia ter de pular para achar duas de uma peça rara?

**Em `src/Estoque/Inventory.cs`, substitua**

```csharp
        movement.HasIndex(w => w.Operation).IsUnique().HasDatabaseName("ux_operation");
        movement.HasOne<Part>().WithMany(p => p.Withdrawals)
```

**Por**

```csharp
        movement.HasIndex(w => w.Operation).IsUnique().HasDatabaseName("ux_operation");
        movement.HasIndex(w => new { w.PartId, w.Id }).HasDatabaseName("ix_part_history");
        movement.HasOne<Part>().WithMany(p => p.Withdrawals)
```

A igualdade em `part_id` fixa o início da chave e a faixa em `id` permite continuar em ordem. A [documentação de índices com várias colunas](https://www.postgresql.org/docs/18/indexes-multicolumn.html) ajuda a explicar por que inverter os campos muda o acesso. Ainda cabe ao planejador escolher o caminho.

Gere a migration uma única vez. O intervalo do script parte de `Versao`, já aplicada, e termina em `PorPeca`. O arquivo fica no sistema de arquivos de `dev`. Vamos lê-lo antes de tocar no esquema.

```bash
# Máquina
docker compose exec dev dotnet ef migrations add PorPeca --project src/Estoque
docker compose exec dev dotnet ef migrations script Versao PorPeca --project src/Estoque --output /tmp/nove.sql
docker compose exec dev cat /tmp/nove.sql
```

Encontre estas duas instruções. Não as execute à mão.

```sql
DROP INDEX "IX_withdrawals_part_id";
CREATE INDEX ix_part_history ON withdrawals (part_id, id);
```

Por que saiu um índice? O novo também começa pela chave estrangeira. O EF deixou de criar o índice simples por convenção. Compare o método `Down` para ver como recuperaria o desenho anterior. A criação comum de um índice pode bloquear escritas durante a construção. Em uma tabela grande, meça em uma cópia representativa e planeje a janela ou avalie uma construção concorrente com suas restrições transacionais.

```bash
# Máquina
./m ef database update
./m sql -c '\d withdrawals'
```

Confira `ix_part_history` e a permanência de `ux_operation`. Um organiza acesso, o outro impede comprovantes duplicados. Para ler o script outra vez, `./m ef migrations script Versao PorPeca` continua disponível.

## O formulário encheu. Existe outra folha?

Com limite dois, guarde uma fotografia da página quando há exatamente duas saídas. Faça a terceira retirada e consulte a primeira página de novo. Quais campos devem mudar?

| Estado do histórico | Operações exibidas | Próxima posição |
| --- | --- | --- |
| 41, 45 | 41 e 45 | Nenhuma |
| 41, 45, 59 | 41 e 45 | 45 |
| Mesma lista após 45 | 59 | Nenhuma |

![O banco lê 41, 45 e 59. O cliente recebe 41 e 45 e começa depois de 45. O movimento 59 aparece na segunda página.](imagens/pagina.png)

A primeira página tem duas linhas em ambos os ensaios. Só a presença da linha adicional justifica anunciar continuação. Troque temporariamente a condição `rows.Length > size` por `rows.Length >= size`. Preveja a primeira verificação que falhará, rode o cliente desta aula e depois restaure o sinal. O erro aparece **antes** de inserirmos a terceira saída. Se o teste começasse com três, a primeira página ainda pareceria correta.

## Atravesse a fronteira entre páginas

No fim do laço de `scripts/http.sh`, `id` designa a última peça criada e `route` aponta para as baixas dela. Há uma saída confirmada e duas unidades disponíveis. Vamos consumir as duas antes de consultar. Antes da segunda baixa do laço, o teste confere as duas operações pelo número de pedido e exige `next` explicitamente nulo. Ao final, pede a última página com dois limites distintos. Os números de movimento vêm do banco. Os números das operações vêm do cliente. Conferir os dois protege a ordem e a identidade das linhas.

**Em `scripts/http.sh`, substitua**

```bash
call 400 '/pecas?limit=101'
```

**Por**

```bash
call 400 '/pecas?limit=101'

history="$base/pecas/$id/historico"
call 400 "/pecas/$id/historico?limit=0"
call 400 "/pecas/$id/historico?after=-1"
initial=$op
for i in 1 2; do
    op=$(cat /proc/sys/kernel/random/uuid)
    call 204 "$route" --json "$(jq -nc --arg x "$op" '{operation:$x,quantity:1}')"
    if [[ $i == 1 ]]; then
        middle=$op
        curl -fsS "$history?limit=2" | jq -e --arg a "$initial" --arg b "$middle" \
            'has("next") and .next==null and [.items[].operation]==[$a,$b]' >/dev/null
    fi
done
first=$(curl -fsS "$history?limit=2")
jq -e --arg a "$initial" --arg b "$middle" \
    '[.items[].operation]==[$a,$b] and [.items[].quantity]==[1,1]' <<<"$first" >/dev/null
next=$(jq -er '.next' <<<"$first")
jq -e '(.items|length)==2 and .items[0].id<.items[1].id and .next==.items[1].id' \
    <<<"$first" >/dev/null
curl -fsS "$history?after=$next&limit=2" | jq -e --arg op "$op" --argjson n "$next" \
    '(.items|length)==1 and .items[0].id>$n and .items[0].operation==$op and .next==null' >/dev/null
curl -fsS "$history?after=$next&limit=1" | jq -e --arg op "$op" \
    'has("next") and .next==null and [.items[].operation]==[$op]' >/dev/null
echo 'OK — três movimentos em duas páginas'
```

Para ver a prova neste capítulo, rode a API em um terminal e o cliente em outro, na própria bancada de estudo. O cliente cria peças fictícias a cada execução.

```bash
# Máquina A
./m run
```

```bash
# Máquina B
docker compose exec dev bash scripts/http.sh http://127.0.0.1:5096
```

Na sessão persistente de `./m shell`, a forma equivalente é `bash scripts/http.sh http://127.0.0.1:5096`. Escolha uma delas. Depois de conferir a mensagem de três movimentos em duas páginas, pare A com Ctrl+C. A prova em banco descartável do capítulo 7 agora inclui esse caso.

## Exercício · O movimento que chegou tarde

Uma transação reservou o identificador 58 e ainda não confirmou. Outra confirmou 59. O cliente avançou até 59. A primeira confirma em seguida. A próxima chamada com `after=59` vai recuperar 58?

**Resposta comentada.** Não. A ordem da sequência permite navegar por uma ordem única, mas a ordem de confirmação pode ser diferente. Cada página aqui faz uma nova leitura. Para fechar um relatório com uma visão estável, poderíamos gerar o extrato inteiro em uma transação com a visibilidade adequada e paginar o resultado materializado. Para consumir eventos sem perdas, precisaríamos de um protocolo de entrega próprio. Releia as condições de [paginação por chave no EF Core](https://learn.microsoft.com/en-us/ef/core/querying/pagination) antes de transformar um cursor de tela em marcador de processamento.

**A seguir** · [Quando o filtro traz uma linha a mais](10%20-%20Quando%20o%20filtro%20traz%20uma%20linha%20a%20mais.md)
