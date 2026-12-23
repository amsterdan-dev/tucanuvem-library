# 12. Duas pessoas salvaram. Qual edição sobreviveu?

Ana e Bruno saem da reunião com propostas diferentes.

> Ana quer que o servidor avise quando outra pessoa já tiver mudado o chamado. Bruno pergunta por que o sistema não pode simplesmente aceitar a correção do título.

Os dois têm razão sobre o que desejam. O servidor, porém, recebeu de Bruno um título corrigido **e** a prioridade normal. Imagine duas situações. Na primeira, ele nem viu a mudança de prioridade. Na segunda, viu e decidiu revertê-la. O corpo enviado seria idêntico. O que o cliente precisa acrescentar ao pedido para que a API reconheça a diferença?

Use a etapa 11 com armazenamento em memória. A primeira experiência deve falhar em preservar a alteração. Se estiver no projeto final, retome a cópia guardada no fim do 11. Sem essa cópia, você pode reconstruir até o 11 ou seguir para “Conheça a versão que acabou de ler” com o projeto pronto. Encerre uma bancada antes de abrir a outra na mesma porta.

## Primeiro, consiga perder a edição

Inicie com `./m up` e `./m run` na máquina. Em outro terminal, abra `./m shell`. Antes de rodar o bloco, desenhe três colunas com o que Ana vê, o que Bruno vê e o que existe no servidor. Altere uma coluna apenas quando aquele participante souber de algo novo.

```bash
# dev B
url=http://127.0.0.1:5094/chamados/42
ana='{"title":"Erro ao imprmir","priority":"urgente"}'
bruno='{"title":"Erro ao imprimir","priority":"normal"}'
curl -i "$url"
curl -i "$url"
curl -i -X PUT "$url" --json "$ana"
curl -sS "$url" | jq .
curl -i -X PUT "$url" --json "$bruno"
curl -sS "$url" | jq .
```

As duas escritas terminam em `204`. A prioridade passa por `urgente` e volta a `normal`. Se a leitura imediatamente depois de Ana já trouxer `normal`, retome o registro singleton do capítulo 3. É importante reproduzir a falha certa.

O `lock` tornou cada operação individual indivisível para os outros acessos protegidos pelo mesmo objeto. Entre o GET de Bruno e o PUT dele, o servidor soltou o bloqueio e processou outro pedido. Manter uma thread presa enquanto um usuário pensa, toma café ou fecha a aba seria uma péssima maneira de esperar sua decisão.

## Combine uma condição com o cliente

Uma **ETag** é uma etiqueta que identifica uma versão da representação. O servidor a envia em um cabeçalho da resposta. O cliente guarda o valor, inclusive as aspas. Quando pretende substituir o chamado, devolve a etiqueta em `If-Match`. Assim, o PUT ganha uma condição. Grave se uma das versões indicadas ainda corresponder à representação atual.

Use `"v7"` e `"v8"` como nomes curtos no papel. No programa, as etiquetas são opacas. O cliente não calcula a próxima e não precisa saber como ela foi gerada.

| Momento | O cliente envia | Resposta | Estado que ficou no servidor |
| --- | --- | --- | --- |
| Ana e Bruno leem | Dois GETs | Ambos recebem `"v7"` | normal |
| Ana grava | PUT com `If-Match: "v7"` | `204` | urgente, agora `"v8"` |
| Bruno grava | PUT com `If-Match: "v7"` | `412` | urgente, ainda `"v8"` |
| Bruno relê e revisa | GET e um novo PUT com `"v8"` | `200` e `204` | título corrigido e prioridade urgente |

O servidor só detecta que a versão mudou. A diferença entre uma decisão consciente e um engano continua dependendo da pessoa que compara as duas versões.

## Dois usos para a mesma etiqueta

Em uma leitura, o navegador pode perguntar “a cópia que tenho ainda serve?”. Em uma escrita, a pergunta é “o estado sobre o qual tomei a decisão continua atual?”. Confundir as condições inverte o sentido da decisão.

| Cabeçalho do pedido | Operação deste laboratório | Diante de uma etiqueta que coincide |
| --- | --- | --- |
| `If-None-Match` | GET | `304 Not Modified`, reutilize o corpo que já tem |
| `If-Match` | GET | Pode ler se as demais condições permitirem |
| `If-Match` | PUT | Pode gravar se o restante das regras permitir |
| `If-None-Match` | PUT | `412`, a versão atual foi excluída pelo cliente |

Vamos separar a leitura dos cabeçalhos da operação que precisa ser indivisível. Pare A e crie o arquivo seguinte.

**Arquivo `src/Pauta.Api/Versioning.cs`**

```csharp
using Microsoft.Net.Http.Headers;

record Snapshot(Ticket Value, Guid Version)
{
    public string Tag => $"\"{Version:N}\"";
}

static class Versioning
{
    private static bool ValidList(IList<EntityTagHeaderValue> tags) =>
        tags.Count > 0 && (tags.Count == 1 || !tags.Any(t => t.Equals(EntityTagHeaderValue.Any)));

    private static IResult InvalidTag() =>
        Results.Problem(statusCode: 400, title: "Etiqueta inválida.");

    public static IResult Read(HttpContext context, Snapshot snapshot)
    {
        var tag = new EntityTagHeaderValue(snapshot.Tag);
        if (context.Request.Headers.TryGetValue("If-Match", out var required))
        {
            if (!EntityTagHeaderValue.TryParseStrictList(required, out var tagsRequired)
                || !ValidList(tagsRequired))
                return InvalidTag();
            if (!tagsRequired.Any(t => t.Equals(EntityTagHeaderValue.Any) || t.Compare(tag, true)))
                return Results.Problem(statusCode: 412, title: "A etiqueta não corresponde à versão atual.");
        }
        bool unchanged = false;
        if (context.Request.Headers.TryGetValue("If-None-Match", out var raw))
        {
            if (!EntityTagHeaderValue.TryParseStrictList(raw, out var tags) || !ValidList(tags))
                return InvalidTag();
            unchanged = tags.Any(t => t.Equals(EntityTagHeaderValue.Any) || t.Compare(tag, false));
        }
        context.Response.Headers.ETag = snapshot.Tag;
        context.Response.Headers.CacheControl = "private, no-cache";
        if (unchanged) return Results.StatusCode(304);
        return TypedResults.Ok(snapshot.Value);
    }

    public static IResult? Require(HttpContext context, out string[] expected)
    {
        expected = [];
        if (!context.Request.Headers.TryGetValue("If-Match", out var raw))
        {
            context.Response.Headers.CacheControl = "no-store";
            return Results.Problem(statusCode: 428, title: "Envie a etiqueta da leitura.");
        }
        if (!EntityTagHeaderValue.TryParseStrictList(raw, out var tags)
            || tags.Count == 0 || tags.Any(t => t.Equals(EntityTagHeaderValue.Any)))
            return Results.Problem(statusCode: 400, title: "Forneça etiquetas explícitas.");

        var allowed = tags.Where(t => !t.IsWeak);
        if (context.Request.Headers.TryGetValue("If-None-Match", out var other))
        {
            if (!EntityTagHeaderValue.TryParseStrictList(other, out var excluded) || !ValidList(excluded))
                return InvalidTag();
            allowed = allowed.Where(candidate =>
                !excluded.Any(t => t.Equals(EntityTagHeaderValue.Any) || t.Compare(candidate, false)));
        }

        expected = allowed.Select(t => t.ToString()).ToArray();
        return null;
    }
}
```

`Snapshot` mantém a representação e sua versão juntas. `Guid` fornece um novo identificador a cada mudança aceita. `N` formata os dígitos sem hífens. As aspas fazem parte da sintaxe da etiqueta. O serviço oferece uma representação JSON com serialização fixa por versão. Se houver variantes, mudanças na geração de bytes ou uma nova edição do servidor que altere a representação sem alterar o registro persistido, a estratégia de geração precisa levar isso em conta.

`private` impede o uso em caches compartilhados. `no-cache` permite guardar e exige revalidação antes de reutilizar. `no-store` pede que a resposta não seja armazenada. Observe a diferença nas [diretivas de cache da RFC 9111](https://www.rfc-editor.org/rfc/rfc9111.html#section-5.2.2).

A força da comparação depende do cabeçalho. `If-Match` exige comparação forte. `If-None-Match` usa comparação fraca, inclusive no PUT. Se o cliente enviar os dois, [avalie primeiro If-Match](https://www.rfc-editor.org/rfc/rfc9110.html#section-13.2.2). Um GET com uma etiqueta exigida diferente da atual e `If-None-Match: *` falha com `412` antes de chegar à condição que poderia dar `304`.

O prefixo `W/` marca uma etiqueta fraca. Antes de rodar os testes, imagine que a versão atual seja `"abc"`. Que resposta você espera para um GET com `If-None-Match: W/"abc"`? E para um PUT com `If-Match: W/"abc"`? No GET, a equivalência basta para reusar a cópia e o servidor devolve `304`. No PUT, a comparação forte falha e a tentativa recebe `412`.

Imagine um PUT com duas etiquetas aceitas em `If-Match`, A e B. Se `If-None-Match` também proíbe A, só B pode autorizar a gravação. Por isso retiramos da lista as candidatas excluídas e entregamos o restante à gravação. Com `If-None-Match: *`, nenhuma candidata sobrevive. Compare com uma consulta anterior à gravação. Que outra pessoa poderia trocar a etiqueta no intervalo?

`If-Match: *` expressa existência no protocolo. No GET aceitamos esse teste. No PUT escolhemos recusá-lo por política nessa tela porque queremos uma versão explícita. A lista de etiquetas permite apresentar várias candidatas. O curinga só vale sozinho. Na nossa API, quando analisamos uma condição e encontramos uma lista malformada, devolvemos `400`. Ignorar uma exclusão escrita sem aspas poderia autorizar justamente a edição que o cliente tentou impedir. Usar o parser da biblioteca evita dividir o texto por vírgulas que façam parte de uma etiqueta.

## A comparação precisa ficar junto da gravação

Substitua o armazenamento inteiro. Procure primeiro `Replace` e observe o que ocorre antes de atribuir a nova versão. Depois procure `Find` e confira se corpo e etiqueta podem ser lidos de instantes diferentes.

**Arquivo `src/Pauta.Api/TicketStore.cs`**

```csharp
sealed class TicketStore
{
    private readonly object gate = new();
    private int lastId = 42;
    private readonly Dictionary<int, Snapshot> tickets = new()
    {
        [42] = new(new Ticket(42, "Erro ao imprmir", "normal"), Guid.NewGuid())
    };

    public Page List(int after, int limit, string? priority)
    {
        lock (gate)
        {
            var rows = tickets.Values.Select(s => s.Value)
                .Where(t => t.Id > after && (priority == null || t.Priority == priority))
                .OrderBy(t => t.Id).Take(limit + 1).ToArray();
            return Page.From(rows, limit);
        }
    }

    public Snapshot? Find(int id)
    {
        lock (gate)
            return tickets.GetValueOrDefault(id);
    }

    public Ticket Create(Edit edit)
    {
        lock (gate)
        {
            var item = new Ticket(++lastId, edit.Title!, edit.Priority!);
            tickets.Add(item.Id, new(item, Guid.NewGuid()));
            return item;
        }
    }

    public int Close(int id)
    {
        lock (gate)
        {
            if (!tickets.TryGetValue(id, out var current)) return 404;
            if (!current.Value.Closed)
                tickets[id] = new(current.Value with { Closed = true }, Guid.NewGuid());
            return 204;
        }
    }

    public int Replace(int id, Edit edit, string[] expected)
    {
        lock (gate)
        {
            if (!tickets.TryGetValue(id, out var current)) return 404;
            if (current.Value.Closed) return 409;
            if (!expected.Contains(current.Tag, StringComparer.Ordinal)) return 412;
            tickets[id] = new(new Ticket(id, edit.Title!, edit.Priority!), Guid.NewGuid());
            return 204;
        }
    }
}
```

A instância de `Snapshot` é imutável. Uma leitura pode sair do bloqueio e só depois serializar o objeto. A próxima escrita troca o par inteiro. O encerramento também altera a versão, mas repetir o encerramento de um item já fechado conserva a etiqueta. A listagem continua mostrando os itens sem expor os detalhes internos do armazenamento.

**Encontre a janela de corrida.** Mova a comparação para fora do `lock` apenas no papel. Ana e Bruno comparam a mesma versão e ambos passam. Em seguida as duas atribuições são executadas em sequência, cada uma protegida. O último corpo volta a vencer. A região crítica precisa incluir a decisão e a escrita.

## Traduza a resposta nas duas implementações

**Em `src/Pauta.Api/Actions.cs`, substitua**

```csharp
    public IResult Get(int id) =>
        db.Find(id) is { } ticket ? Results.Ok(ticket) : Missing();
```

**Por**

```csharp
    public IResult Get(int id, HttpContext ctx) =>
        db.Find(id) is { } snapshot ? Versioning.Read(ctx, snapshot) : Missing();
```

**Em `src/Pauta.Api/Actions.cs`, substitua**

```csharp
    public IResult Replace(int id, Edit edit)
    {
        if (rules.Check(edit) is { } error) return error;
        return Outcome(db.Replace(id, edit));
    }
```

**Por**

```csharp
    public IResult Replace(int id, Edit edit, HttpContext ctx)
    {
        if (rules.Check(edit) is { } error) return error;
        if (Versioning.Require(ctx, out var expected) is { } failure) return failure;
        return Outcome(db.Replace(id, edit, expected));
    }
```

**Em `src/Pauta.Api/Actions.cs`, substitua**

```csharp
        409 => Results.Problem(statusCode: 409, title: "Chamado encerrado."),
```

**Por**

```csharp
        412 => Results.Problem(statusCode: 412, title: "Releia o chamado antes de editar."),
        409 => Results.Problem(statusCode: 409, title: "Chamado encerrado."),
```

Leve o contexto da requisição ao serviço. Na versão minimal ele é um parâmetro especial. No controller, a propriedade já existe.

**Em `src/Pauta.Api/Routes.cs`, substitua**

```csharp
        group.MapGet("/{id:int}", (int id, Actions service) => service.Get(id));
```

**Por**

```csharp
        group.MapGet("/{id:int}", (int id, Actions service, HttpContext ctx) => service.Get(id, ctx));
```

**Em `src/Pauta.Api/Routes.cs`, substitua**

```csharp
        group.MapPut("/{id:int}", (int id, Edit edit, Actions service) => service.Replace(id, edit));
```

**Por**

```csharp
        group.MapPut("/{id:int}", (int id, Edit edit, Actions service, HttpContext ctx) =>
            service.Replace(id, edit, ctx));
```

**Em `src/Pauta.Api/TicketsController.cs`, substitua**

```csharp
    public IResult Get(int id) => service.Get(id);
```

**Por**

```csharp
    public IResult Get(int id) => service.Get(id, HttpContext);
```

**Em `src/Pauta.Api/TicketsController.cs`, substitua**

```csharp
    public IResult Replace(int id, [FromBody] Edit edit) => service.Replace(id, edit);
```

**Por**

```csharp
    public IResult Replace(int id, [FromBody] Edit edit) => service.Replace(id, edit, HttpContext);
```

| Situação em uma edição comum | Resposta da API |
| --- | --- |
| DTO com prioridade inválida | `422` antes de examinar a versão |
| Edição válida sem `If-Match` | `428 Precondition Required` |
| `If-Match` ou `If-None-Match` malformado, ou `If-Match: *` no PUT | `400` |
| Com cabeçalho válido, chamado ausente ou encerrado | `404` ou `409` |
| Em chamado aberto, a versão atual não satisfaz as condições | `412 Precondition Failed` |
| Edição aceita | `204 No Content` |

No [428](https://www.rfc-editor.org/rfc/rfc6585.html#section-3) explicitamos `no-store`. O `204` não inclui um novo validador. O servidor recebeu JSON, guardou propriedades e pode serializá-las com outra disposição de bytes. A [regra de PUT para validadores](https://www.rfc-editor.org/rfc/rfc9110.html#section-9.3.4) exige que a representação tenha sido salva sem transformação para enviar esse validador na resposta de sucesso. Aqui a próxima etiqueta vem de um GET.

## Conheça a versão que acabou de ler

Inicie a API com `./m run` na máquina, após `./m up` se necessário. Na janela B, entre em `./m shell` se ainda estiver na máquina. O roteiro a seguir começa com um processo novo. Use o mesmo Bash até o fim para preservar as variáveis.

```bash
# dev B
url=http://127.0.0.1:5094/chamados/42
ana='{"title":"Erro ao imprmir","priority":"urgente"}'
bruno='{"title":"Erro ao imprimir","priority":"normal"}'
curl -i "$url"
curl -i -X PUT "$url" --json "$ana"
```

O GET contém `ETag`. O PUT ainda não devolveu essa etiqueta ao servidor, por isso recebe `428`. Nenhum dado mudou. Agora capture os dois pares de cabeçalhos e corpos separadamente.

```bash
# dev B
lab=$(mktemp -d)
curl -fsS -D "$lab/ana.h" -o "$lab/ana.json" "$url"
curl -fsS -D "$lab/bruno.h" -o "$lab/bruno.json" "$url"
cat "$lab/ana.h"
jq . "$lab/bruno.json"
```

`mktemp -d` cria uma pasta temporária dentro do container. `-D` grava os cabeçalhos, `-o` grava o corpo e `-f` acusa como erro um status HTTP de falha. Para estudar os erros usaremos `-i` sem `-f`. Observe as aspas da etiqueta. Uma linha de cabeçalho HTTP termina com retorno de carro e quebra de linha. Vamos remover o retorno de carro e conservar as aspas.

```bash
# dev B
awk 'tolower($1)=="etag:" {sub(/\r$/, "", $2); print $2}' "$lab/ana.h"
```

Nossos identificadores não têm espaços. O segundo campo contém a etiqueta completa. `tolower` permite encontrar o nome do cabeçalho sem depender de maiúsculas. Dê um nome a essa extração para repetir a operação em B.

```bash
# dev B
etiqueta() {
    awk 'tolower($1)=="etag:" {sub(/\r$/, "", $2); print $2}' "$1"
}
a=$(etiqueta "$lab/ana.h")
b=$(etiqueta "$lab/bruno.h")
test -n "$a" && test "$a" = "$b" && echo "Mesma versão"
```

Prossiga quando aparecer `Mesma versão`. A função pertence a esta sessão de Bash. Não precisamos transportar os arquivos temporários para a máquina.

## Deixe Bruno decidir

```bash
# dev B
curl -i -X PUT "$url" -H "If-Match: $a" --json "$ana"
curl -i -X PUT "$url" -H "If-Match: $b" --json "$bruno"
curl -fsS -D "$lab/atual.h" -o "$lab/atual.json" "$url"
jq . "$lab/atual.json"
```

Procure `204`, depois `412`. O `-H` envia o cabeçalho e o Bash expande o valor que guardamos. A prioridade deve continuar `urgente` e o erro no título ainda deve estar lá. Um servidor que atualizasse o chamado e só depois devolvesse `412` passaria numa checagem superficial dos códigos. A leitura seguinte detecta essa implementação incorreta.

Compare o que Bruno recebeu antes com o que existe agora. Ele pretende reaplicar apenas o título corrigido. A partir do documento atual, use `jq` para criar uma nova representação e examine-a antes de salvar.

```bash
# dev B
jq . "$lab/bruno.json" "$lab/atual.json"
nova=$(etiqueta "$lab/atual.h")
revisado=$(jq -c '{title:"Erro ao imprimir", priority}' "$lab/atual.json")
echo "$revisado"
```

A projeção conserva a prioridade atual e escolhe apenas os campos de entrada. Reenviar o objeto de leitura completo incluiria `id` e `closed`, que o DTO recusa. Se o corpo conserva a prioridade urgente, confirme a edição.

```bash
# dev B
curl -i -X PUT "$url" -H "If-Match: $nova" --json "$revisado"
curl -sS "$url" | jq .
```

A última leitura deve trazer `Erro ao imprimir` e `urgente`. Repetir o corpo antigo com uma etiqueta nova teria anulado o trabalho de Ana. Se o novo PUT receber outro `412`, alguém alterou o chamado durante a revisão. Volte a comparar antes de salvar.

### Economize a transferência do corpo

Com o mesmo `lab`, guarde a última leitura e peça revalidação.

```bash
# dev B
curl -fsS -D "$lab/cache.h" -o "$lab/cache.json" "$url"
atual=$(etiqueta "$lab/cache.h")
curl -i -H "If-None-Match: $atual" "$url"
jq . "$lab/cache.json"
```

O `304` não traz corpo novo. O JSON exibido foi lido do arquivo do cliente. Se outra edição acontecer entre as duas consultas, um `200` com o novo corpo é uma resposta correta. Este validador poupa transferência. O servidor ainda precisou buscar a versão atual.

### Agora inverta a ordem

Para a segunda demonstração do sumário, use a API **em memória**. Reinicie o processo em A para voltar ao estado inicial. Em B, repita os passos de “Conheça a versão que acabou de ler”, até ver `Mesma versão`. Use as etiquetas novas. Agora execute só as duas linhas de PUT de “Deixe Bruno decidir” em ordem inversa, seguidas do GET e do `jq`. Antes de olhar a resposta, escreva o título e a prioridade que você espera encontrar.

Bruno deve receber `204` e Ana, `412`. Confira “Erro ao imprimir” e prioridade `normal`. A correção de Bruno sobreviveu. Para conciliar as duas mudanças, desta vez Ana precisa reler a ficha antes de editar a prioridade. No capítulo 16, dois processos vão disputar a gravação sem que você controle a ordem de chegada.

## Faça o teste exigir a causa correta

O corpo pode continuar idêntico mesmo se o servidor tiver trocado a versão. Guarde a etiqueta da ficha aberta e confira as duas evidências depois de cada recusa.

**Em `scripts/http.sh`, substitua**

```bash
cp "$body" "$dir/open"
still_open() {
    call 200 GET "$path"
    cmp "$dir/open" "$body"
}
```

**Por**

```bash
cp "$body" "$dir/open"
openTag=$(field etag)
still_open() {
    call 200 GET "$path"
    cmp "$dir/open" "$body"
    test "$(field etag)" = "$openTag"
}
```

O caso que espera `409` para um chamado encerrado precisa agora levar uma etiqueta. A última resposta em `scripts/http.sh` antes dessa tentativa é a leitura do chamado fechado. Capture o cabeçalho enquanto ainda pertence a essa resposta. Agora repita o encerramento e leia a ficha outra vez. Se uma confirmação repetida gerasse uma nova etiqueta, os dois pedidos ainda responderiam 204. A comparação das etiquetas é que revela esse trabalho a mais.

**Em `scripts/http.sh`, substitua**

```bash
call 409 PUT "$path" --json "$post"
```

**Por**

```bash
closedTag=$(field etag)
[[ -n $openTag && $closedTag != "$openTag" ]]
cp "$body" "$dir/closed"
call 204 POST "$path/encerramento" -H "Authorization: Bearer $boss"
call 200 GET "$path"
[[ -n $closedTag && $(field etag) == "$closedTag" ]]
jq -e '.closed==true' "$body" >/dev/null
call 409 PUT "$path" --json "$post" -H "If-Match: $closedTag"
call 200 GET "$path"
test "$(field etag)" = "$closedTag"
cmp "$dir/closed" "$body"
```

Na ficha aberta, tente salvar o título com NUL do capítulo 5, desta vez com a etiqueta correta. O `422` indica a recusa. Conferir os bytes da ficha e a etiqueta depois da resposta mostra se a tentativa deixou alguma mudança. Só então Ana e Bruno começam a disputa.

Acrescente a disputa no fim do roteiro. São duas experiências. Na primeira, conhecemos a ordem dos pedidos. Guarde a ficha e a etiqueta depois do sucesso de Ana, antes da tentativa de Bruno. Se capturássemos a etiqueta só depois da recusa, como perceberíamos uma segunda troca indevida de versão? Na segunda, aceitamos qualquer vencedor. `$!` guarda o identificador de cada chamada em segundo plano e `wait` espera os dois resultados.

**Em `scripts/http.sh`, substitua**

```bash
call 400 GET '/chamados?after=abc'
```

**Por**

```bash
call 400 GET '/chamados?after=abc'

ana='{"title":"Erro ao imprmir","priority":"urgente"}'
bruno='{"title":"Erro ao imprimir","priority":"normal"}'
both='{"title":"Erro ao imprimir","priority":"urgente"}'
url=/chamados/42
call 200 GET "$url"
a=$(field etag)
call 200 GET "$url"
b=$(field etag)
[[ -n $a && $a == "$b" ]]
cp "$body" "$dir/unmodified"
call 422 PUT "$url" -H "If-Match: $a" --json "$nul"
jq -e '(.errors.title | length)>0 and (.errors | length == 1)' "$body" >/dev/null
call 200 GET "$url"
test "$(field etag)" = "$a"
cmp "$body" "$dir/unmodified"
call 400 GET "$url" -H 'If-Match: sem-aspas'
call 400 GET "$url" -H 'If-None-Match: sem-aspas'
call 400 GET "$url" -H 'If-Match: *, "outra"'
call 400 PUT "$url" --json "$ana" -H "If-Match: $a" -H 'If-None-Match: sem-aspas'
call 400 PUT "$url" --json "$ana" -H "If-Match: $a" -H 'If-None-Match: *, "outra"'
call 412 GET "$url" -H "If-Match: W/$a"
call 412 GET "$url" -H 'If-Match: "outra"' -H 'If-None-Match: *'
call 200 GET "$url" -H 'If-Match: *'
call 304 GET "$url" -H "If-Match: $a" -H "If-None-Match: W/$a"
test ! -s "$body"
call 412 PUT "$url" --json "$ana" -H "If-Match: $a" -H 'If-None-Match: *'
call 412 PUT "$url" --json "$ana" -H "If-Match: $a" -H "If-None-Match: W/$a"
call 200 GET "$url"
test "$(field etag)" = "$a"
cmp "$body" "$dir/unmodified"
call 304 GET "$url" -H "If-None-Match: W/$a"
test ! -s "$body"
call 428 PUT "$url" --json "$ana"
[[ $(field cache-control) == no-store ]]
call 400 PUT "$url" -H 'If-Match: *' --json "$ana"
call 400 PUT "$url" -H 'If-Match: sem-aspas' --json "$ana"
call 412 PUT "$url" -H "If-Match: W/$a" --json "$ana"
call 204 PUT "$url" -H "If-Match: $a" --json "$ana"
test ! -s "$body"
test -z "$(field etag)"
call 200 GET "$url"
tag=$(field etag)
[[ -n $tag && $tag != "$b" ]]
cp "$body" "$dir/ana"
call 412 PUT "$url" -H "If-Match: $b" --json "$bruno"
call 200 GET "$url"
test "$(field etag)" = "$tag"
cmp "$body" "$dir/ana"
jq -e '.priority=="urgente" and .title=="Erro ao imprmir"' "$body" >/dev/null
call 204 PUT "$url" -H "If-Match: $b, $tag" -H "If-None-Match: W/$b" --json "$both"
call 200 GET "$url"
jq -e '.priority=="urgente" and .title=="Erro ao imprimir"' "$body" >/dev/null
tag=$(field etag)
race() {
    curl -sS --max-time 10 -o /dev/null -w '%{http_code}' -X PUT "$base$url" \
        -H "If-Match: $tag" --json "$1" > "$dir/$2"
}
race "$ana" a & p=$!
race "$bruno" b & q=$!
wait "$p"
wait "$q"
case "$(cat "$dir/a") $(cat "$dir/b")" in
    '204 412') winner=$ana ;;
    '412 204') winner=$bruno ;;
    *) echo "A disputa não teve um único vencedor." >&2; exit 1 ;;
esac
call 200 GET "$url"
jq -e --argjson x "$winner" '.title==$x.title and .priority==$x.priority' "$body" >/dev/null
echo 'OK — um 204, um 412 e o conteúdo do vencedor.'
```

Execute `./m test`. Um cliente com a versão antiga precisa receber `412` e o GET precisa mostrar a edição que venceu. Sem essa segunda verificação, um servidor que gravasse e depois recusasse poderia enganar o teste. O escalonador pode atender uma chamada inteira antes da próxima. A inspeção da seção crítica continua necessária.

## Exercício · O título é de quem?

Suponha que Bruno conheça o valor atual e aceite manter a prioridade de Ana. Enviar sempre o formulário antigo com a etiqueta mais recente eliminaria o `412`. Que teste detecta a perda?

**Resposta comentada.** Confira o título e a prioridade depois da segunda escrita. Obter a etiqueta nova sem comparar os campos só muda a permissão que o cliente está declarando. Se duas pessoas editaram o mesmo campo, a aplicação precisa pedir uma decisão, preservar as intenções para revisão ou aplicar uma regra explícita de mesclagem.

Se Ana encerrar o chamado no meio da revisão, uma operação de edição comum conflita com o estado atual. Nosso armazenamento examina `Closed` antes da comparação. Com uma etiqueta bem formada, mesmo antiga, essa tentativa recebe `409`. Compare com uma versão antiga de um chamado que continua editável, que dá `412`. Essa ordem separa um impedimento independente da versão da [avaliação de pré-condições](https://www.rfc-editor.org/rfc/rfc9110.html#section-13.2).

O bloqueio que protege a gravação existe em uma instância. No capítulo 16 vamos colocar os clientes em servidores diferentes e repetir a prova.

## Corrigir o texto sem perder a urgência

Em memória, reinicie a API, repita “Conheça a versão que acabou de ler” e execute o primeiro bloco de “Deixe Bruno decidir”. Bruno recebeu 412. Um colega propõe ler a etiqueta nova e reenviar o formulário antigo com essa etiqueta. Preveja os dois campos finais antes de tentar.

```bash
# dev B, na experiência em memória
nova=$(etiqueta "$lab/atual.h")
curl -i -X PUT "$url" -H "If-Match: $nova" --json "$bruno"
curl -fsS "$url" | jq '{title,priority}'
```

Confira o resultado. Para recuperar a intenção dos dois, reinicie a API em memória, retome em “Conheça a versão que acabou de ler” e desta vez execute “Deixe Bruno decidir” até a leitura do resultado conciliado. Compare os dois resultados, inclusive os status.

**Resposta comentada.** A etiqueta é recente, mas a prioridade do formulário ainda é normal. Nos dois ensaios a sequência dos três PUTs com etiqueta foi 204, 412 e 204. O formulário antigo deixou a prioridade normal. O conciliado conservou a urgência. Releia a ficha, aplique a correção do título sobre a versão urgente e envie os dados combinados com a etiqueta daquela leitura. Se houver outro conflito, repita a decisão.

**A seguir** · [O cliente tentou de novo](13%20-%20O%20cliente%20tentou%20de%20novo.md)
