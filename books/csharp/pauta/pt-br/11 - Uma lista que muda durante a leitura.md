# 11. Uma lista que muda durante a leitura

Ana abre a fila na segunda-feira. Há quarenta chamados. Quando chega à página dois, o primeiro item é o mesmo que ela acabou de ler. Alguém inseriu um chamado no topo enquanto ela analisava o último da página anterior.

Simule com quatro cartões em ordem decrescente de ID. A primeira página contém 44 e 43. Insira 45 na frente e peça a página que “pula os dois primeiros”. Ela começa em 43. O cliente guardou uma posição e a lista mudou debaixo dele.

## Qual pergunta a próxima página responde?

Vamos organizar o Pauta por ID crescente. Para continuar, o cliente pergunta “o que vem depois do último ID que recebi?”. A ordem é estável e a chave é única. Em uma ordenação por horário precisaríamos de um desempate, como o próprio ID. Em um catálogo pequeno, páginas numeradas ainda podem ser úteis para saltar diretamente à página 20. O cursor que vamos implementar favorece avançar na lista.

| Parâmetro | Se for omitido | Contrato |
| --- | --- | --- |
| `after` | 0 | Somente IDs maiores que esse valor, sem negativos |
| `limit` | 10 | De 1 a 50 itens por resposta |
| `priority` | Todas | `normal` ou `urgente` |

Se a busca devolver exatamente dois itens para `limit=2`, há uma terceira ficha? Não sabemos. Ler uma ficha extra responde a essa pergunta sem obrigar o servidor a contar todas as restantes.

**Arquivo `src/Pauta.Api/Page.cs`**

```csharp
record Page(Ticket[] Items, int? Next)
{
    public static Page From(Ticket[] rows, int limit)
    {
        var items = rows.Take(limit).ToArray();
        return new(items, rows.Length > limit ? items[^1].Id : null);
    }
}
```

Se `limit` é dois e os IDs lidos são 42, 43 e 44, devolvemos 42 e 43, com `next` igual a 43. Se usássemos o 44 como cursor, a próxima consulta pediria IDs maiores que 44 e perderia a ficha que serviu de pista.

## Filtre antes de limitar

**Em `src/Pauta.Api/TicketStore.cs`, substitua**

```csharp
    public Ticket? Find(int id)
```

**Por**

```csharp
    public Page List(int after, int limit, string? priority)
    {
        lock (gate)
        {
            var rows = tickets.Values
                .Where(t => t.Id > after && (priority == null || t.Priority == priority))
                .OrderBy(t => t.Id)
                .Take(limit + 1)
                .ToArray();
            return Page.From(rows, limit);
        }
    }
    public Ticket? Find(int id)
```

`Where` retira os itens anteriores e aplica o filtro. `OrderBy` estabelece a ordem, mesmo que o dicionário tenha sido preenchido em outra sequência. O resultado é materializado dentro do bloqueio, evitando enumerar uma coleção mutável depois de sair da seção protegida. Essa simplicidade tem um custo. Filtrar e ordenar em memória pode reter o bloqueio enquanto uma escrita espera. Um limite de dez itens na resposta não implica que o servidor examinou só dez.

Os parâmetros opcionais são anuláveis para representar a ausência. O serviço decide os padrões e rejeita limites impossíveis antes da consulta. É por isso que `items[^1]` em `Page.From` só é alcançado com ao menos um item.

### O filtro que desapareceu

Ana escolheu a fila urgente. O formulário já tinha um campo escondido e enviou `priority=normal&priority=urgente`. Se o servidor usar apenas o primeiro valor, a resposta trará justamente os chamados que Ana quis deixar de fora. Se converter uma caixa vazia em ausência, poderá trazer a fila inteira. O cliente vê `200` nos dois enganos.

A regra do Pauta é simples. Omita um parâmetro para aceitar o padrão. Se o enviar, forneça um valor só, com conteúdo. A [coleção da consulta HTTP](https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.http.iquerycollection?view=aspnetcore-10.0) conserva os vários valores associados a cada nome. Entregue essa coleção ao serviço de entrada junto dos argumentos convertidos. Assim, se a conversão do framework já recusou um número ruim, o pedido termina ali. Se ela produziu um único número e escondeu outro, a contagem ainda protege a consulta.

**Em `src/Pauta.Api/Actions.cs`, substitua**

```csharp
    public IResult Get(int id) =>
```

**Por**

```csharp
    public IResult List(int? after, int? limit, string? priority, IQueryCollection query)
    {
        bool Invalid(string name) => query.TryGetValue(name, out var values)
            && (values.Count != 1 || string.IsNullOrWhiteSpace(values[0]));

        if (Invalid("after") || Invalid("limit") || Invalid("priority")
            || after < 0 || limit is < 1 or > 50 || priority is not (null or "normal" or "urgente"))
            return Results.Problem(statusCode: 400, title: "Parâmetros de página inválidos.");

        return TypedResults.Ok(db.List(after ?? 0, limit ?? 10, priority));
    }
    public IResult Get(int id) =>
```

A função local `Invalid` só examina a primeira posição quando há exatamente um valor. A avaliação de `&&` para quando a chave está ausente e a de `||` para quando a contagem já denuncia o problema. Isso explica por que uma consulta sem `limit` pode chegar a `limit ?? 10`. A coleção HTTP fica em `Actions`. O armazenamento recebe somente os valores aceitos.

## Dê a mesma leitura às duas entradas

No controller, declare que os três valores vêm da consulta. Na versão minimal, os parâmetros simples que não pertencem ao caminho serão lidos dessa mesma fonte.

**Em `src/Pauta.Api/TicketsController.cs`, substitua**

```csharp
    [HttpGet("{id:int}")]
```

**Por**

```csharp
    [HttpGet]
    public IResult List([FromQuery] int? after, [FromQuery] int? limit, [FromQuery] string? priority) =>
        service.List(after, limit, priority, Request.Query);
    [HttpGet("{id:int}")]
```

**Em `src/Pauta.Api/Routes.cs`, substitua**

```csharp
        group.MapGet("/{id:int}", (int id, Actions service) => service.Get(id));
```

**Por**

```csharp
        group.MapGet("/", (int? after, int? limit, string? priority, Actions service, HttpContext ctx) =>
            service.List(after, limit, priority, ctx.Request.Query));
        group.MapGet("/{id:int}", (int id, Actions service) => service.Get(id));
```

A adição do GET na coleção não substitui o POST de abertura. O método continua fazendo parte da seleção da rota.

## Insira uma ficha durante a leitura

Comece com um processo novo em A. Em B, crie um segundo chamado para que a primeira página com limite um tenha continuação.

```bash
# dev B
u=http://127.0.0.1:5094/chamados
curl -fsS "$u" --json '{"title":"Papel","priority":"normal"}' | jq .
primeira=$(curl -fsS "$u?limit=1")
echo "$primeira" | jq .
cursor=$(echo "$primeira" | jq -er .next)
curl -fsS "$u" --json '{"title":"Balança","priority":"urgente"}' | jq .
curl -fsS "$u?after=$cursor&limit=2" | jq .
```

Em uma instância nova, espere 42 na primeira leitura e 43 e 44 na seguinte. As aspas na URL protegem o `&`, que no Bash também serve para iniciar um comando em segundo plano. O novo chamado ficou visível. Essa é uma fila viva, sem a promessa de reproduzir uma fotografia do início da navegação.

```bash
# dev B
curl -i "$u?priority=urgente&limit=1"
curl -i "$u?after=2147483647"
curl -i "$u?after=abc"
curl -i "$u?limit=0"
```

Uma lista vazia tem uma representação válida, `{"items":[],"next":null}`, e retorna `200`. Compare com um GET de item inexistente. A conversão de `abc` dá `400` antes da regra de paginação. Zero é um inteiro válido que a regra recusa. O endereço inicial e o filtro devem acompanhar o cursor. Reaproveitar um cursor da fila completa numa nova consulta de urgentes pode esconder itens.

## Exija que a página avance

Mantenha em A a API que recebeu Papel e Balança. Use um terceiro terminal da máquina para `./m test`. A suíte inicia e encerra processos próprios. Se você já encerrou a API de A, inicie outra com a versão deste capítulo e refaça em B o bloco “Insira uma ficha durante a leitura” antes do exercício de urgência.

**Em `scripts/http.sh`, substitua**

```bash
call 200 GET "$path"
cp "$body" "$dir/open"
```

**Por**

```bash
call 200 GET "/chamados?after=${path##*/}"
jq -e '.items==[] and .next==null' "$body" >/dev/null
call 200 GET "$path"
cp "$body" "$dir/open"
```

A expressão `${path##*/}` remove tudo até a última barra. Na base em memória recém-iniciada, nenhum chamado deve aparecer depois da primeira abertura válida. Se um POST recusado gravar uma ficha, a lista vai denunciá-lo.

Amplie a suíte ao final de `scripts/http.sh`. A primeira linha da substituição é a âncora. Ao final da edição, ela deve aparecer uma única vez.

**Em `scripts/http.sh`, substitua**

```bash
call 409 PUT "$path" --json "$post"
```

**Por**

```bash
call 409 PUT "$path" --json "$post"

call 200 GET '/chamados?limit=1'
cursor=$(jq -er 'select((.items | length)==1 and .next==.items[0].id) | .next' "$body")
call 201 POST /chamados --json '{"title":"Novo","priority":"urgente"}'
new_id=$(jq -er .id "$body")
call 200 GET "/chamados?after=$cursor&limit=2"
jq -e --argjson ids "[${path##*/},$new_id]" \
    '([.items[].id]==$ids) and .next==null' "$body" >/dev/null
call 200 GET '/chamados?priority=urgente'
jq -e --argjson id "$new_id" '([.items[].id]==[$id]) and .items[0].priority=="urgente"' "$body" >/dev/null
call 200 GET '/chamados?after=2147483647'
jq -e '.items==[] and .next==null' "$body" >/dev/null
call 400 GET '/chamados?priority=normal&priority=urgente'
call 400 GET '/chamados?priority='
call 400 GET '/chamados?after='
call 400 GET '/chamados?limit='
call 400 GET '/chamados?limit=1&limit=1'
call 400 GET '/chamados?after=0&after=2'
call 400 GET '/chamados?limit=0'
call 400 GET '/chamados?after=abc'
```

Rode `./m test`. `jq -er` extrai o valor de `next`. O Bash o insere em `after=$cursor` na URL. Já `--argjson` entrega ao `jq` os IDs esperados como números ou como lista de números para comparar com a resposta. Na primeira página com limite um, `select` exige que o cursor seja o ID que acabamos de ler. Um cursor errado poderia fazer a próxima página repetir esse mesmo item. Conferimos os dois IDs esperados na ordem e exigimos o fim da lista. Consulte também a discussão sobre [paginação por chave e por deslocamento](https://learn.microsoft.com/en-us/ef/core/querying/pagination). O princípio de ordenação se aplica mesmo antes de usarmos SQL.

Faça uma contraprova numa cópia. Copie a pasta do projeto para fora da original, sem os artefatos de compilação nem o `.env`. Abra outro terminal da máquina na cópia. Por padrão as duas pastas usam o mesmo nome de projeto Compose. Sem mudar esse nome, `./m test` pode rodar no container da outra pasta. Escolha um nome exclusivo e uma porta livre. No Linux, se você ajustou `DEV_UID` e `DEV_GID`, repita os dois ajustes na cópia.

```bash
# Máquina, na cópia
export COMPOSE_PROJECT_NAME=pauta-contraprova-11 PAUTA_HTTP_PORT=15094
./m up
./m test
```

Mantenha o terminal aberto. Troque `Invalid("priority")` por `false` no serviço e repita `./m test`. Observe em qual modo a consulta com duas prioridades chega a `200`. Uma recusa em apenas um modo pode vir da própria conversão. Restaure a verificação e exija `400` nos dois, preservando o `200` para uma prioridade única. Quando terminar, execute `./m down` na cópia e feche só esse terminal. Na pasta original continuam A e B. Se um dia a tela aceitar várias filas, faça o contrato receber uma lista, decida se a ordem importa e conserve os filtros ao avançar o cursor.

## Exercício · Uma urgência ficou para trás

Confira primeiro se o papel ainda é o 43 e a balança é o 44. Se perdeu essa fila, refaça as duas aberturas em um processo novo. Na bancada em B só a balança é urgente. Com limite um, o campo `next` ainda é nulo. Crie outro urgente antes de pedir a primeira página. Depois, promova o chamado do papel, que tem ID menor que o da balança. O papel aparecerá na página seguinte? Preveja os IDs antes da última consulta.

```bash
# dev B, no mesmo processo que abriu Papel e Balança
curl -fsS "$u" --json '{"title":"Caixa","priority":"urgente"}' | jq .id
cursor=$(curl -fsS "$u?priority=urgente&limit=1" | jq -er .next)
echo "$cursor"
curl -i -X PUT "$u/43" --json '{"title":"Papel","priority":"urgente"}'
curl -fsS "$u?priority=urgente&after=$cursor&limit=1" | jq .
curl -fsS "$u?priority=urgente" | jq '.items | map(.id)'
```

Use o ID do papel que você obteve se não for 43. Como alertaria a equipe?

**Resposta comentada.** Na sequência acima, o cursor é 44, o PUT devolve 204 e a próxima página traz só 45. A nova consulta desde o início encontra 43, 44 e 45. A condição `id > after` exclui o 43 da continuação. Para uma fila operacional, pode fazer sentido avisar que há mudanças e oferecer atualizar desde o início. Para uma auditoria exata, precisamos definir um instante de referência e consultar um conjunto consistente. O cursor isolado não fornece essa garantia. Até uma sequência de banco pode entregar números em uma ordem e confirmar transações em outra.

## Quem ficou na página anterior?

Ninguém editou as fichas desta vez. Os chamados 41 e 43 estão com prioridade normal. Os chamados 42 e 44 são urgentes. Ana pede um urgente por página e recebe o 42. Em seguida, muda o filtro para prioridade normal. O aplicativo conserva o cursor 42. Qual chamado Ana vai ver primeiro? O que você mudaria no aplicativo?

**Resposta comentada.** O primeiro normal depois de 42 é o 43. A ficha 41 ficou de fora, embora Ana nunca a tenha visto. A chave 42 só indicava progresso na fila de urgentes. Ao trocar o filtro, recomece sem cursor ou restaure a posição já visitada na fila escolhida, se essa for a promessa da tela. Para distinguir os dois problemas deste capítulo, refaça a troca sem editar nenhum dado. Se ainda faltar a ficha 41, investigue quais parâmetros o cliente conservou.

Antes de editar o próximo capítulo, guarde uma cópia da pasta do projeto fora da pasta atual. Inclua `m`, os fontes, os roteiros, o Dockerfile de desenvolvimento e as configurações versionáveis. Deixe de fora `bin`, `obj`, `.env` e os dados locais. Assim você poderá repetir a perda da atualização na etapa 11. Na primeira passagem, continue na pasta atual.

**A seguir** · [Duas pessoas salvaram. Qual edição sobreviveu?](12%20-%20Duas%20pessoas%20salvaram.%20Qual%20edi%C3%A7%C3%A3o%20sobreviveu.md)
