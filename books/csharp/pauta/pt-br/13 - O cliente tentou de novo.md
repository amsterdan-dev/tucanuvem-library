# 13. O cliente tentou de novo

O elevador fecha a porta. Ana toca em “Abrir chamado” e a rede do celular desaparece. No andar seguinte, o aplicativo informa que não conseguiu confirmar o envio. Ela toca de novo. Na mesa do suporte, duas impressoras com o mesmo defeito viraram dois atendimentos.

**O que Ana sabe?** Ela tem uma falha de comunicação. O pedido pode ter parado no aparelho, chegado à API sem terminar ou sido gravado antes que a resposta se perdesse. Se a tela prometer “nada foi salvo”, pode induzi-la a criar uma duplicata.

## Produza a ambiguidade

Use uma instância nova da etapa 12. Em B, descarte a primeira resposta e tente de novo com o mesmo corpo.

```bash
# dev B
u=http://127.0.0.1:5094/chamados
pedido='{"title":"Impressora da expedição","priority":"normal"}'
curl -sS "$u" --json "$pedido" -o /dev/null
curl -i "$u" --json "$pedido"
curl -fsS "$u?after=42" | jq '.items | map([.id,.title])'
```

O descarte simula a falta do recibo para quem decide repetir. Não interrompemos a conexão. Assim sabemos que a primeira chamada terminou e conseguimos reproduzir o caso difícil sem depender da rede. Em uma base nova, a fila exibe 43 e 44.

Comparar títulos não resolve. Duas pessoas podem relatar falhas independentes usando exatamente esse texto. Compare com o PUT anterior. A tentativa repetida com a etiqueta velha pode receber `412`. Ainda assim, o efeito pretendido da edição ocorreu uma única vez. A [RFC 9110 sobre idempotência](https://www.rfc-editor.org/rfc/rfc9110.html#section-9.2.2) trata do efeito pretendido de repetir o pedido. Uma resposta idêntica é uma promessa adicional.

## Dê um nome à tentativa antes de enviá-la

No Pauta o aplicativo gera uma chave ao confirmar o formulário, salva a chave com os dados pendentes e usa a mesma combinação até obter uma resposta conclusiva. Um novo chamado recebe outra chave. Gerar a chave no servidor ao receber o primeiro POST teria um problema curioso. Se a resposta sumisse, como o cliente descobriria a chave?

Definimos uma convenção local para `Idempotency-Key`. A tabela supõe um corpo válido.

| Pedido | O que gravar | O que responder |
| --- | --- | --- |
| Sem chave | Um chamado por envio | `201` com o endereço novo |
| Chave malformada ou UUID zero | Nada | `400` |
| UUID novo com hífens | Chamado e recibo | `201` com o endereço novo |
| Chave conhecida e mesmos campos | Nada | `201` com o corpo e o endereço originais |
| Chave conhecida e campos diferentes | Nada | `409` |

O recibo precisa sobreviver à edição do chamado. Guarde a versão da criação em outro dicionário. Os objetos são imutáveis, então uma edição posterior troca o objeto no armazenamento sem modificar o recibo.

**Em `src/Pauta.Api/TicketStore.cs`, substitua**

```csharp
    private int lastId = 42;
```

**Por**

```csharp
    private readonly Dictionary<Guid, Ticket> receipts = new();
    private int lastId = 42;
```

**Em `src/Pauta.Api/TicketStore.cs`, substitua**

```csharp
    public Ticket Create(Edit edit)
    {
        lock (gate)
        {
            var item = new Ticket(++lastId, edit.Title!, edit.Priority!);
            tickets.Add(item.Id, new(item, Guid.NewGuid()));
            return item;
        }
    }
```

**Por**

```csharp
    public Ticket? Create(Edit edit, Guid? key)
    {
        lock (gate)
        {
            if (key is Guid k && receipts.TryGetValue(k, out var old))
                return old.Title == edit.Title && old.Priority == edit.Priority ? old : null;

            var item = new Ticket(++lastId, edit.Title!, edit.Priority!);
            tickets.Add(item.Id, new(item, Guid.NewGuid()));
            if (key is Guid token) receipts.Add(token, item);
            return item;
        }
    }
```

Encontre o instante em que uma segunda requisição com a mesma chave poderia furar a regra. Dentro de um único processo, o mesmo `lock` protege a consulta, a reserva do ID e as gravações. Confiar apenas em um dicionário capaz de suportar acessos concorrentes ainda deixaria várias operações a coordenar.

## Compare o pedido que entendemos

**Em `src/Pauta.Api/Actions.cs`, substitua**

```csharp
    public IResult Create(Edit edit)
    {
        if (rules.Check(edit) is { } error) return error;
        var saved = db.Create(edit);
        return TypedResults.Created($"/chamados/{saved.Id}", saved);
    }
```

**Por**

```csharp
    public IResult Create(Edit edit, HttpContext ctx)
    {
        if (rules.Check(edit) is { } error) return error;
        Guid? key = null;
        if (ctx.Request.Headers.TryGetValue("Idempotency-Key", out var raw))
        {
            if (!Guid.TryParseExact(raw.ToString(), "D", out var parsed) || parsed == Guid.Empty)
                return Results.Problem(statusCode: 400, title: "Chave inválida.");
            key = parsed;
        }
        var saved = db.Create(edit, key);
        if (saved is null)
            return Results.Problem(statusCode: 409, title: "Chave usada com outro pedido.");
        return TypedResults.Created($"/chamados/{saved.Id}", saved);
    }
```

O `Guid?` separa chave ausente de chave inválida. A grafia `D` usa grupos de dígitos hexadecimais separados por hífens. A comparação do conteúdo ocorre depois da leitura do JSON. Mudar a ordem das propriedades preserva os valores. Alterar uma maiúscula do título muda o valor. Como a validação vem primeiro, um pedido com prioridade inválida recebe `422` mesmo se reutilizar uma chave conhecida.

**Em `src/Pauta.Api/Routes.cs`, substitua**

```csharp
        group.MapPost("/", (Edit edit, Actions service) => service.Create(edit))
```

**Por**

```csharp
        group.MapPost("/", (Edit edit, Actions service, HttpContext ctx) => service.Create(edit, ctx))
```

**Em `src/Pauta.Api/TicketsController.cs`, substitua**

```csharp
    public IResult Create([FromBody] Edit edit) => service.Create(edit);
```

**Por**

```csharp
    public IResult Create([FromBody] Edit edit) => service.Create(edit, HttpContext);
```

Reinicie A. Em B, gere a chave **uma vez**. O arquivo virtual do Linux fornece um UUID novo a cada leitura. Ele existe dentro do container inclusive quando a máquina usa outro sistema.

```bash
# dev B
u=http://127.0.0.1:5094/chamados
pedido='{"title":"Impressora da expedição","priority":"normal"}'
key=$(cat /proc/sys/kernel/random/uuid)
cab="Idempotency-Key: $key"
curl -sS "$u" --json "$pedido" -H "$cab" -o /dev/null
curl -i "$u" --json '{"priority":"normal","title":"Impressora da expedição"}' -H "$cab"
curl -i "$u" --json '{"title":"Balança","priority":"normal"}' -H "$cab"
curl -fsS "$u?after=42" | jq '.items | map(.id)'
```

Espere `201` com o endereço do primeiro chamado, `409` para a balança e apenas um ID na lista. Para ver de novo o recibo, repita a linha que usa `"$pedido"` e `"$cab"`, trocando `-sS` por `-i` e retirando `-o /dev/null`. Consulte a lista novamente para confirmar o mesmo ID. Se executar a linha que produz `key` e remontar `cab`, terá declarado uma intenção nova.

## Guarde o recibo como prova

**Em `scripts/http.sh`, substitua**

```bash
echo 'OK — um 204, um 412 e o conteúdo do vencedor.'
```

**Por**

```bash
echo 'OK — um 204, um 412 e o conteúdo do vencedor.'

key=$(cat /proc/sys/kernel/random/uuid)
call 400 POST /chamados --json "$post" -H 'Idempotency-Key: abc'
call 201 POST /chamados --json "$post" -H "Idempotency-Key: $key"
first=$(field location)
cp "$body" "$dir/receipt"
call 201 POST /chamados --json "$post" -H "Idempotency-Key: $key"
test "$(field location)" = "$first"
cmp "$body" "$dir/receipt"
call 200 GET "$first"
saved_tag=$(field etag)
test -n "$saved_tag"
for different in '{"title":"Fila parada","priority":"urgente"}' '{"title":"Fila nova","priority":"normal"}'; do
    call 409 POST /chamados --json "$different" -H "Idempotency-Key: $key"
    call 200 GET "$first"
    test "$(field etag)" = "$saved_tag"
    cmp "$body" "$dir/receipt"
done
call 201 POST /chamados --json "$post" -H "Idempotency-Key: $key"
test "$(field location)" = "$first"
cmp "$body" "$dir/receipt"
call 204 PUT "$first" --json "$both" -H "If-Match: $saved_tag"
call 200 GET "$first"
updated=$(field etag)
[[ -n $updated && $updated != "$saved_tag" ]]
jq -e --argjson x "$both" '.title==$x.title and .priority==$x.priority' "$body" >/dev/null
cp "$body" "$dir/edited"
call 201 POST /chamados --json "$post" -H "Idempotency-Key: $key"
test "$(field location)" = "$first"
cmp "$body" "$dir/receipt"
call 200 GET "$first"
test "$(field etag)" = "$updated"
cmp "$body" "$dir/edited"
call 200 GET "/chamados?after=$new_id"
jq -e --argjson id "${first##*/}" '([.items[].id]==[$id]) and .next==null' "$body" >/dev/null
echo 'OK — repetição recuperou o mesmo recibo.'
```

Execute `./m test`. A função `field` lê o último cabeçalho recebido. Salvamos `Location` e copiamos o corpo antes que a chamada seguinte sobrescreva esses arquivos. `cmp` termina com sucesso quando os arquivos são idênticos. Não exigimos igualdade do identificador de rastreamento. Há dois pedidos HTTP mesmo quando uma única ficha foi aberta.

Antes da última repetição, editamos a ficha. Tente prever as duas leituras. O POST repetido precisa devolver o recibo de abertura, e o GET deve conservar a nova edição e a etiqueta que ela ganhou. Se ambos devolverem a ficha atual, perdemos o recibo. Se ambos devolverem a original, perdemos a edição. Por fim, a consulta depois de `new_id`, a última abertura válida do capítulo 11, deve trazer só o ID do recibo. Assim percebemos até uma duplicata criada silenciosamente enquanto a resposta repetia o recibo certo.

**Qual campo o servidor comparou?** Se mudarmos título e prioridade juntos, até uma implementação que só compara o título devolverá `409`. Por isso a primeira tentativa muda só a prioridade e a segunda muda só o título. Depois de cada recusa, releia a ficha. Por fim, repita a abertura original. Assim você observa separadamente se a ficha e o recibo sobreviveram.

## Exercício · Um recibo desatualizado

No mesmo terminal, descubra o ID devolvido, promova o chamado a urgente e repita a abertura. Qual prioridade a resposta do POST deve mostrar? E a do GET?

```bash
# dev B
id=$(curl -fsS "$u" --json "$pedido" -H "$cab" | jq -er .id)
tag=$(curl -fsS -D - -o /dev/null "$u/$id" |
  awk 'tolower($1)=="etag:" {sub(/\r$/, "", $2); print $2}')
curl -i -X PUT "$u/$id" -H "If-Match: $tag" \
  --json '{"title":"Impressora da expedição","priority":"urgente"}'
curl -fsS "$u" --json "$pedido" -H "$cab" | jq .priority
curl -fsS "$u/$id" | jq .priority
```

**Resposta comentada.** O POST confirma a abertura com prioridade normal. O GET informa a urgência atual. Uma tela que substituísse o estado atual pelo recibo pareceria desfazer a edição. Depois de confirmar a criação, use o endereço para atualizar a tela.

A solução ainda esquece os recibos na reinicialização e consome memória a cada chave. Uma API de várias organizações precisaria vincular a chave à operação e à identidade autorizada, decidir por quanto tempo honrá-la e proteger os dados guardados. A chave sozinha não prova identidade. No capítulo 16 vamos resolver a sobrevivência ao processo. Ainda precisaremos distinguir o compromisso de gravar um chamado de efeitos externos como enviar uma notificação.

## O que identifica a intenção?

Dois chamados iguais chegaram com segundos de diferença. Um pode ser a repetição de um envio sem resposta. O outro pode vir de uma segunda impressora. Como escolher o que deve ser reaproveitado?

**Resposta comentada.** O cliente guarda a chave criada para cada intenção antes de enviar. Ao perder a resposta, repete o mesmo pedido com a mesma chave. Uma abertura independente recebe outra chave. Comparar só título e prioridade juntaria dois incidentes legítimos.

**A seguir** · [O cliente foi embora e a API continuou trabalhando](14%20-%20O%20cliente%20foi%20embora%20e%20a%20API%20continuou%20trabalhando.md)
