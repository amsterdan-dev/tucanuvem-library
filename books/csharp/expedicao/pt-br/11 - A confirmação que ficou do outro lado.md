# 11. A confirmação que ficou do outro lado

São 17h58. O balcão diz que o serviço demorou demais. A etiqueta existe? Se você responder que não, peça a alguém que olhe o banco antes de apertar o botão mais uma vez.

Vamos dar nomes aos processos. `gateway` atende o operador em `/despachos`. `partner` é um intermediário controlado pelo teste. `api` representa a transportadora com o PostgreSQL do capítulo anterior. O pedido atravessa os três. A resposta pode parar no meio.

```text
Balcão      gateway       partner      api       PostgreSQL
   | POST       |            |          |             |
   |----------->|----------->|--------->|----INSERT-->|
   |            |            |<---------|<---número---|
   |            X            | segura a resposta
   | sem confirmação         |
```

O X marca o processo que vamos interromper quando o número já tiver voltado ao intermediário.

## Defina um orçamento para insistir

**Arquivo `src/Shipping/Partner.cs`**

```csharp
using System.Text.Json;

namespace Shipping;

public static class Partner
{
    public static void MapPartner(this WebApplication app, Uri url)
    {
        var client = new HttpClient { BaseAddress = url, Timeout = TimeSpan.FromSeconds(4) };
        app.Lifetime.ApplicationStopped.Register(client.Dispose);

        app.MapPost("/despachos", async Task<IResult> (Parcel parcel, CancellationToken ct) =>
        {
            if (parcel.Shipment == Guid.Empty || !Postage.Accepts(parcel.Grams))
                return Results.BadRequest();
            for (int attempt = 1; attempt <= 2; attempt++)
            {
                try
                {
                    using var body = new StringContent(
                        JsonSerializer.Serialize(parcel, JsonSerializerOptions.Web),
                        System.Text.Encoding.UTF8, "application/json");
                    using var response = await client.PostAsync("/etiquetas", body, ct);
                    if (response.StatusCode == System.Net.HttpStatusCode.Conflict)
                        return Results.Conflict();
                    if (!response.IsSuccessStatusCode) return Results.StatusCode(502);
                    var label = await response.Content.ReadFromJsonAsync<Label>(ct);
                    if (label is not { Number: > 0 } || label.Shipment != parcel.Shipment
                        || label.Grams != parcel.Grams) return Results.StatusCode(502);
                    return Results.Ok(label);
                }
                catch (JsonException) { return Results.StatusCode(502); }
                catch (HttpRequestException) { }
                catch (OperationCanceledException) when (!ct.IsCancellationRequested) { }
            }
            return Results.StatusCode(504);
        });
    }
}
```

Há até duas chamadas com a mesma remessa. Esse limite só faz sentido porque testamos o tratamento da chave no destinatário. O construtor de `StringContent` produz um corpo de tamanho conhecido, que o intermediário de laboratório sabe ler. A instância de `HttpClient` vive com a aplicação. Cada corpo e cada resposta vivem apenas por uma tentativa.

Um conflito volta ao operador. Para conteúdo ilegível ou inconsistente, devolvemos `502`. Uma interrupção de transporte ou o fim do prazo permite outra tentativa. Ao esgotar as duas devolvemos `504`, uma simplificação deste balcão. O filtro da exceção evita insistir se o próprio operador já cancelou. Quatro segundos são o prazo de **cada** chamada. Em uma implantação real, avalie também o prazo completo, a espera entre tentativas e a sobrecarga causada pelas repetições.

**Em `src/Shipping/Program.cs`, substitua**

```csharp
}).Produces<Label>().ProducesProblem(400).ProducesProblem(409);

app.MapQuoteRoutes();
app.MapGet("/pronto", () => Results.Ok(new { service = "expedicao" }));
```

**Por**

```csharp
}).Produces<Label>().ProducesProblem(400).ProducesProblem(409);

if (builder.Configuration["Partner"] is { } partner)
    app.MapPartner(new Uri(partner));
app.MapQuoteRoutes();
app.MapGet("/pronto", () => Results.Ok(new { service = "expedicao" }));
```

## Produza a falha no ponto certo

Escolhemos pesos como seletores **somente no simulador**. Cada peso identifica uma única história em uma execução nova. O intermediário primeiro recebe uma confirmação do servidor persistente. Só depois aumenta o contador e decide o que fazer com a resposta.

| Peso | Ação após gravar | O que o balcão deve ver |
| --- | --- | --- |
| 801 | Fechar a primeira conexão | Sucesso na segunda chamada |
| 802 | Entregar JSON incompleto | 502 após uma tentativa |
| 803 | Segurar as duas respostas além do prazo | 504 apesar do registro |
| 804 | Segurar apenas a primeira | Conexão perdida e sucesso após reinício |

**Arquivo `scripts/partner.py`**

```python
from collections import Counter
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from threading import Lock
from urllib.error import HTTPError
from urllib.request import Request, urlopen
import json
import time

counts, lock = Counter(), Lock()


class Relay(BaseHTTPRequestHandler):
    def reply(self, data, status=200):
        self.send_response(status)
        self.send_header("Content-Type", "application/json")
        self.end_headers()
        self.wfile.write(data)

    def do_GET(self):
        with lock:
            report = json.dumps(counts).encode()
        self.reply(report)

    def do_POST(self):
        body = self.rfile.read(int(self.headers["Content-Length"]))
        grams = json.loads(body)["grams"]
        req = Request("http://api:8080/etiquetas", body, {"Content-Type": "application/json"})
        try:
            with urlopen(req, timeout=3) as response:
                result = response.read()
        except HTTPError as error:
            self.reply(error.read(), error.code)
            return
        with lock:
            counts[grams] += 1
            first = counts[grams] == 1
        if grams == 801 and first:
            return
        if grams == 802:
            self.reply(b"{")
            return
        if grams == 803 or (grams == 804 and first):
            time.sleep(10)
            return
        self.reply(result)


ThreadingHTTPServer(("0.0.0.0", 8090), Relay).serve_forever()
```

O servidor aceita chamadas em outras threads enquanto uma delas espera. Um servidor de uma thread enfileiraria a repetição atrás do atraso anterior e mudaria o experimento. O cadeado protege o contador. Nenhuma pausa é feita com ele adquirido.

**Em `compose.lab.yaml`, substitua**

```yaml
      ConnectionStrings__Depot: Host=db;Database=postgres;Username=postgres;Password=${LAB_PASSWORD}
  client:
```

**Por**

```yaml
      ConnectionStrings__Depot: Host=db;Database=postgres;Username=postgres;Password=${LAB_PASSWORD}
  gateway:
    build: .
    environment:
      ASPNETCORE_HTTP_PORTS: 8080
      Partner: http://partner:8090
  partner:
    build: ./dev
    volumes:
      - ./scripts:/proof:ro
    command: ["python3", "/proof/partner.py"]
  client:
```

## Interrompa quem ainda deve a resposta

O comando [`docker compose kill -s KILL gateway`](https://docs.docker.com/reference/cli/docker/compose/kill/) termina abruptamente o processo. Confira o projeto selecionado. O script recebe o nome criado por `db.sh` e inclui `-p` e `-f` em cada operação. Não execute esse trecho contra um ambiente compartilhado.

**Arquivo `scripts/faults.sh`**

```bash
#!/usr/bin/env bash
set -euo pipefail
dc() { docker compose -p "$project" -f compose.lab.yaml "$@"; }
project=${1:?Projeto descartável}
client() { dc run --rm -T client "$@"; }
ready() {
    client curl -fsS --retry 15 --retry-all-errors --retry-delay 1 \
        --max-time 2 http://gateway:8080/pronto
}
post() {
    local grams=$1
    local data="{\"shipment\":\"11111111-1111-4111-8111-111111111$grams\",\"grams\":$grams}"
    client curl --max-time 16 -sS -o /dev/null -w '%{http_code}' \
        --json "$data" http://gateway:8080/despachos
}
ready
client curl -fsS --retry 15 --retry-all-errors --retry-delay 1 http://partner:8090
test "$(post 801)" = 200
test "$(post 802)" = 502
test "$(post 803)" = 504

post 804 &
pending=$!
client bash -ec '
for i in {1..100}; do
    if curl -fsS http://partner:8090 | jq -e ".[\"804\"] == 1"; then exit 0; fi
    sleep 0.05
done
exit 1'
dc kill -s KILL gateway
if wait "$pending"; then echo 'Cliente recebeu resposta antes da queda'; exit 1; fi
dc start gateway
ready
test "$(post 804)" = 200
client curl -fsS http://partner:8090 |
    client jq -e '. == {"801":2,"802":1,"803":2,"804":2}'
echo 'OK — perda, JSON inválido, prazo e queda'
```

`&` deixa a requisição de 804 g em andamento. `$!` guarda o processo que esperamos depois. O sinal para derrubar é observar uma confirmação no intermediário. Esperar um segundo e torcer para o banco já ter respondido tornaria o resultado dependente do computador. Se o cliente terminar normalmente, a prova rejeita o ensaio. Em uma máquina sobrecarregada até a janela de quatro segundos pode passar. Investigue o contador e a ordem dos eventos antes de mudar um prazo.

**Em `scripts/db.sh`, substitua**

```bash
echo 'OK — restrição, rollback e concorrência'
```

**Por**

```bash
echo 'OK — restrição, rollback e concorrência'
dc up -d --build partner gateway
bash scripts/faults.sh "exp-db-$$"
test "$(sql -c 'SELECT count(*) FROM labels WHERE grams BETWEEN 801 AND 804')" = 4
echo 'OK — quatro remessas, quatro registros'
```

```bash
# Máquina
bash scripts/db.sh
./m db
```

Espere uma conexão encerrada no caso de 804 g. Nesta bancada o curl informou `Empty reply from server`. O `000` indica ausência de status HTTP. Confira as mensagens de sucesso posteriores e o código final do script. O contador registra sete confirmações para quatro remessas. O banco deve conter quatro linhas nessa faixa.

## Exercício · Posso devolver o dinheiro agora

O cliente recebeu `504` no caso de 803 g. O que escrever no registro de atendimento?

**Resposta comentada.** Registre a chave, o prazo esgotado e o resultado ainda desconhecido para o operador. Consulte a transportadora pela mesma chave antes de decidir por outra emissão ou estorno. Vimos duas confirmações da operação e uma etiqueta persistida. Não instrumentamos um sistema financeiro. Seria incorreto inferir o número de cobranças a partir deste ensaio.

**A seguir** · [Quem pode confirmar a entrega](12%20-%20Quem%20pode%20confirmar%20a%20entrega.md)
