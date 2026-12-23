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
        var seconds = app.Configuration.GetValue("PartnerSeconds", 4);
        if (seconds is < 1 or > 90) throw new InvalidOperationException("Confira PartnerSeconds.");
        var client = new HttpClient { BaseAddress = url, Timeout = TimeSpan.FromSeconds(seconds) };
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
| 805 | Responder com um JSON válido que diz 806 g | 502 após uma tentativa |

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
        if grams == 805:
            wrong = dict(json.loads(result), grams=806)
            self.reply(json.dumps(wrong).encode())
            return
        if grams == 803:
            time.sleep(10)
        if grams == 804 and first:
            time.sleep(120)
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
      PartnerSeconds: ${LAB_WINDOW:-4}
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
    client bash -ec '
        status=$(curl --max-time 110 -sS -o /tmp/body -w "%{http_code}" \
            --json "$1" http://gateway:8080/despachos)
        if [[ $status != 200 ]]; then echo "$status"; exit 0; fi
        if [[ $(jq -r .grams <<<"$1") == 805 ]]; then
            echo "Envio de 805 g esperava 502 e recebeu 200 com $(jq -r .grams /tmp/body) g." >&2
            exit 1
        fi
        jq -er --argjson sent "$1" "
            select(.shipment==\$sent.shipment and .grams==\$sent.grams
                and (.number|type)==\"number\" and .number>0)
            | [.shipment,.shipment,.grams,.number] | join(\"|\")
        " /tmp/body
    ' -- "$data"
}
ready
client curl -fsS --retry 15 --retry-all-errors --retry-delay 1 --max-time 2 http://partner:8090
first=$(post 801)
test "$(post 802)" = 502
if [[ $(post 803) != 504 ]]; then
    echo 'O prazo de 803 g deveria terminar antes da resposta. Confira LAB_WINDOW.' >&2
    exit 1
fi
test "$(post 805)" = 502

export LAB_WINDOW=90
dc up -d --no-deps --force-recreate gateway
ready
post 804 &
pending=$!
dc exec -T partner bash -ec '
for i in {1..400}; do
    if curl -fsS --max-time 2 http://localhost:8090 | jq -e ".[\"804\"] == 1"; then exit 0; fi
    sleep 0.05
done
exit 1'
dc kill -s KILL gateway
if wait "$pending"; then
    echo 'Cliente recebeu resposta antes da queda'; exit 1
else
    rc=$?
    [[ $rc == 52 || $rc == 56 ]] || { echo "Falha inesperada no cliente: $rc"; exit 1; }
fi
dc start gateway
ready
again=$(post 804)
client curl -fsS --max-time 2 http://partner:8090 |
    client jq -e '. == {"801":2,"802":1,"803":2,"804":2,"805":1}'
rows=$(dc exec -T db psql -X -qAt -v ON_ERROR_STOP=1 -U postgres -c '
    SELECT request,shipment,grams,number FROM labels
    WHERE grams BETWEEN 801 AND 805 ORDER BY grams')
for weight in 801 802 803 804 805; do
    id="11111111-1111-4111-8111-111111111$weight"
    readout=
    while IFS= read -r row; do
        if [[ $row == "$id|$id|$weight|"* ]]; then readout=$row; fi
    done <<<"$rows"
    [[ -n $readout ]] || { echo "Confira a gravação de $weight g." >&2; exit 1; }
    if [[ $weight == 801 ]]; then test "$readout" = "$first"; fi
    if [[ $weight == 804 ]]; then test "$readout" = "$again"; fi
done
echo 'OK — perda, JSON inválido, prazo e queda'
```

No caso de 803 g, o parceiro prepara uma resposta válida e espera dez segundos antes de entregá-la. Se a janela for grande demais, a chamada terá sucesso e a prova falhará. Simplesmente fechar a conexão depois da espera seria ambíguo, pois a aplicação também responde `504` após duas falhas de transporte. As duas tentativas vencem em quatro segundos cada. O de 804 g pergunta outra coisa. Se o banco já confirmou a operação e o processo cair antes de avisar o balcão, será seguro pedir outra vez?

Imagine que o Docker leve cinco segundos para abrir e encerrar o cliente que observa o contador. Com a mesma janela de quatro segundos, a segunda tentativa pode entregar a etiqueta antes da interrupção. O teste acabaria medindo a velocidade da máquina.

Por isso recriamos só o `gateway` com uma janela de 90 segundos para este ensaio. O intermediário segura a primeira resposta por 120 segundos. A queda continua condicionada à confirmação no contador. A sondagem usa `exec` no próprio intermediário, sem criar outro contêiner. Não precisamos esperar os 90 segundos. A margem maior serve para dar tempo à orquestração.

`&` deixa o pedido em andamento e `$!` guarda o processo que vamos aguardar. Aceitamos apenas a conexão fechada sem resposta ou a falha de recepção do `curl` (52 ou 56). Uma expiração no cliente, uma falha do Docker e até um `200` antes da hora invalidam o ensaio. Depois do reinício, outros dois indícios precisam concordar com a interrupção. O contador deve marcar exatamente duas chamadas de 804 g e a etiqueta recuperada precisa ter o mesmo número do banco.

**Em `scripts/db.sh`, substitua**

```bash
echo 'OK — restrição, rollback e concorrência'
```

**Por**

```bash
echo 'OK — restrição, rollback e concorrência'
export LAB_WINDOW=4
dc up -d --build partner gateway
bash scripts/faults.sh "$project"
test "$(sql -c 'SELECT count(*) FROM labels WHERE grams BETWEEN 801 AND 805')" = 5
echo 'OK — cinco remessas, cinco registros'
```

```bash
# Máquina
bash scripts/db.sh
./m db
```

Espere uma conexão encerrada no caso de 804 g. O `curl` pode informar `Empty reply from server`. A requisição interrompida precisa terminar com falha de transporte. Não houve um código HTTP para o cliente interpretar. Confira as mensagens de sucesso posteriores e o código final do script. O contador registra oito confirmações para cinco remessas. O banco deve conter cinco linhas nessa faixa.

**Por que guardar duas respostas e consultar cinco linhas?** Para 801 e 804 g o balcão acabou recebendo uma etiqueta. O cliente confere remessa e peso com o que enviou. Em seguida, compara o número com o que o banco gravou para aquela caixa. Para 802 e 805 g, a resposta veio quebrada ou descrevia outra pesagem. Para 803 g, o prazo se esgotou. Nesses três casos o cliente não recebeu uma etiqueta em que pudesse confiar. O ensaio consegue olhar o banco por fora e mostrar o que aconteceu. O atendente não tem como descobrir isso apenas pelo código HTTP.

Experimente retirar a comparação do peso em `Partner.cs`. A resposta inválida do caso de 802 g continua recusada. A de 805 g agora passa pelo leitor de JSON. A prova deve falhar e mostrar que recebeu 200 com 806 g em vez de 502. Reponha a comparação e repita.

## Exercício · Posso devolver o dinheiro agora

O cliente recebeu `504` no caso de 803 g. O que escrever no registro de atendimento?

**Resposta comentada.** Registre a chave, o prazo esgotado e o resultado ainda desconhecido para o operador. Consulte a transportadora pela mesma chave antes de decidir por outra emissão ou estorno. Vimos duas confirmações da operação e uma etiqueta persistida. Não instrumentamos um sistema financeiro. Seria incorreto inferir o número de cobranças a partir deste ensaio.

**A seguir** · [Quem pode confirmar a entrega](12%20-%20Quem%20pode%20confirmar%20a%20entrega.md)
