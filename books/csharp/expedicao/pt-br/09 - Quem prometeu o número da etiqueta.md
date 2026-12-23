# 9. Quem prometeu o número da etiqueta

O balcão imprime `#1 · 501 g` na primeira caixa de uma instalação vazia. Quem garante que a versão de sexta ainda fala a língua do balcão? Vamos fazer duas perguntas. O que mudou na descrição publicada pela API? O que acontece quando um programa escrito por outra equipe tenta usá-la?

## Primeiro, descreva a versão que funciona hoje

O [gerador de OpenAPI do ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/openapi/aspnetcore-openapi?view=aspnetcore-10.0) precisa de ajuda para descrever um manipulador que devolve vários tipos de resultado. Anote o sucesso e os problemas conhecidos. Exponha o documento apenas na bancada de desenvolvimento.

**Em `src/Shipping/Shipping.csproj`, substitua**

```xml
  </PropertyGroup>
</Project>
```

**Por**

```xml
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.AspNetCore.OpenApi" Version="10.0.16" />
  </ItemGroup>
</Project>
```

**Em `src/Shipping/Program.cs`, substitua**

```csharp
builder.Services.AddSingleton<Quotes>();
builder.Services.AddProblemDetails();
builder.Services.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = false);
var app = builder.Build();
app.UseStatusCodePages();

app.MapPost("/etiquetas", (Parcel parcel, Desk desk) =>
```

**Por**

```csharp
builder.Services.AddSingleton<Quotes>();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = false);
var app = builder.Build();
app.UseStatusCodePages();
if (app.Environment.IsDevelopment()) app.MapOpenApi();

app.MapPost("/etiquetas", (Parcel parcel, Desk desk) =>
```

**Em `src/Shipping/Program.cs`, substitua**

```csharp
        return Results.Problem(statusCode: 409, title: "Remessa já usada com outro peso");
    }
});

app.MapQuoteRoutes();
```

**Por**

```csharp
        return Results.Problem(statusCode: 409, title: "Remessa já usada com outro peso");
    }
}).Produces<Label>().ProducesProblem(400).ProducesProblem(409);

app.MapQuoteRoutes();
```

```bash
# Máquina, A
./m run
```

```bash
# Máquina, B
docker compose exec dev bash
```

```bash
# dev B
curl -fsS http://127.0.0.1:5097/openapi/v1.json |
  jq -S '{
    result: .paths["/etiquetas"].post.responses["200"].content["application/json"].schema."$ref",
    fields: (.components.schemas.Label.properties | map_values(.type))
  }'
exit
```

Pare A. `$ref` aponta para a definição de `Label`. Guardamos o destino dessa referência e os tipos das propriedades, com as chaves em ordem. Esta é a versão anterior para as alterações que faremos a seguir.

Crie a subpasta `labs/Contract` pelo editor.

**Arquivo `labs/Contract/approved.json`**

```json
{
  "fields": {
    "grams": [
      "integer",
      "string"
    ],
    "number": [
      "integer",
      "string"
    ],
    "shipment": "string"
  },
  "result": "#/components/schemas/Label"
}
```

Surpresa da bancada. O documento admite inteiro ou texto para `number` e `grams`. Quem exige números no corpo precisa verificar a resposta. Nossa seleção também deixa de fora obrigatoriedade, formatos, pedidos e erros. Uma equipe responsável pelo documento inteiro deve comparar esses itens entre versões e classificar as diferenças com os consumidores.

## Escreva o outro lado sem referenciar Shipping

O programa abaixo representa o balcão. Ele envia o pedido e lê um recibo próprio. Se a API mudar o nome de uma propriedade, o compilador deste programa não fica sabendo. É essa independência que faltava no capítulo anterior.

**Arquivo `labs/Contract/Contract.csproj`**

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="PactNet" Version="5.1.0" />
  </ItemGroup>
</Project>
```

**Arquivo `labs/Contract/Program.cs`**

```csharp
using System.Net;
using System.Net.Http.Json;
using PactNet;
using PactNet.Verifier;

var server = new Uri(args[0]);
var dir = args[1];
var order = new { shipment = "AAAAAAAA-AAAA-4AAA-8AAA-AAAAAAAAAAAA", grams = 501 };
var pact = Pact.V4("Balcao", "Expedicao", new PactConfig { PactDir = dir })
    .WithHttpInteractions();
pact.UponReceiving("a primeira remessa do balcao")
    .WithRequest(HttpMethod.Post, "/etiquetas")
    .WithJsonBody(order)
    .WillRespond()
    .WithStatus(HttpStatusCode.OK)
    .WithJsonBody(new { shipment = order.shipment.ToLowerInvariant(), order.grams, number = 1 });

await pact.VerifyAsync(async context =>
{
    using var http = new HttpClient { BaseAddress = context.MockServerUri };
    var receipt = await Counter.Print(http, order.shipment, order.grams);
    if (receipt != "#1 · 501 g") throw new Exception(receipt);
});

using var verifier = new PactVerifier("Expedicao", new PactVerifierConfig());
verifier.WithHttpEndpoint(server)
    .WithFileSource(new FileInfo(Path.Combine(dir, "Balcao-Expedicao.json")))
    .Verify();

record Receipt(Guid Shipment, int Grams, int Number);

static class Counter
{
    public static async Task<string> Print(HttpClient http, string shipment, int grams)
    {
        using var response = await http.PostAsJsonAsync("/etiquetas", new { shipment, grams });
        response.EnsureSuccessStatusCode();
        var label = await response.Content.ReadFromJsonAsync<Receipt>();
        if (label?.Shipment != Guid.Parse(shipment) || label.Grams != grams || label.Number <= 0)
            throw new Exception("Etiqueta incompatível");
        return $"#{label.Number} · {label.Grams} g";
    }
}
```

O pedido escreve a remessa em maiúsculas e a resposta usa minúsculas. São duas grafias do mesmo UUID. Ao comparar valores `Guid`, o consumidor aceita essa diferença sem confundir remessas distintas. Um exemplo só com algarismos não exercitaria a conversão.

Leia em dois tempos. Em `VerifyAsync`, [PactNet](https://github.com/pact-foundation/pact-net) abre um servidor simulado e verifica a requisição que **o consumidor** enviou. O consumidor interpreta a resposta combinada. A interação bem-sucedida gera um arquivo. Em `Verify`, quem recebe a requisição gravada é **o provedor** em execução. O verificador nativo precisa de uma porta alcançável. Um `TestServer` em memória ficaria fora do alcance.

O número exato é uma exigência forte. Vale neste cenário de primeira etiqueta em um depósito vazio, recriado a cada ensaio. Num acordo em que bastasse um número positivo, usaríamos uma regra de correspondência e um teste de domínio para a positividade. Carregar esse `1` para um banco compartilhado criaria uma dependência da ordem dos testes.

## Dê ao provedor uma partida limpa

O script reserva uma pasta, pede ao Kestrel uma porta livre e lê o endereço anunciado. `diff -u` marca com sinais de menos e de mais as linhas que saem e entram. Se houver diferença, o Bash para antes de executar o pacto. A limpeza encerra somente o processo que acabamos de iniciar. Guardamos o pacto apenas durante a prova local.

O `touch` cria o log vazio antes de iniciar a API. Experimente prever o que acontece se o processo que lê o endereço chegar primeiro. Com o arquivo já criado, ele recebe uma linha vazia e tenta outra vez. Sem o arquivo, `sed` falharia e encerraria o teste antes da verificação do contrato.

**Arquivo `scripts/contract.sh`**

```bash
#!/usr/bin/env bash
set -euo pipefail
work=$(mktemp -d)
cleanup() {
    if [[ -n ${pid:-} ]]; then kill "$pid" || :; wait "$pid" || :; fi
    rm -r -- "$work"
}
trap cleanup EXIT
dotnet build src/Shipping -warnaserror
touch "$work/log"
ASPNETCORE_ENVIRONMENT=Development dotnet src/Shipping/bin/Debug/net10.0/Shipping.dll \
    --urls http://127.0.0.1:0 >"$work/log" 2>&1 &
pid=$!
for i in {1..150}; do
    url=$(sed -n 's/.*Now listening on: \(http:\/\/127\.0\.0\.1:[0-9]*\).*/\1/p' "$work/log")
    if [[ -n $url ]]; then break; fi
    sleep 0.1
done
test -n "$url" || { cat "$work/log"; exit 1; }
curl -fsS "$url/openapi/v1.json" >"$work/spec"
jq -S '{
  result: .paths["/etiquetas"].post.responses["200"].content["application/json"].schema."$ref",
  fields: (.components.schemas.Label.properties | map_values(.type))
}' "$work/spec" >"$work/now"
diff -u labs/Contract/approved.json "$work/now"
PACT_DO_NOT_TRACK=true dotnet run --project labs/Contract -- "$url" "$work"
```

```bash
# Máquina
docker compose exec dev bash scripts/contract.sh
```

Procure `200` e a confirmação do corpo. Registre o atalho depois de entender a ordem. A função `dev` executa o Bash no container com o SDK. Mantemos `fixed` para rejeitar argumentos acidentais. O segundo trecho acrescenta a descrição que aparece em `./m help`.

**Em `m`, substitua**

```bash
        trial run --rm --build -T client ;;
    help|-h|--help)
```

**Por**

```bash
        trial run --rm --build -T client ;;
    contract) fixed "$@"; dev bash scripts/contract.sh ;;
    help|-h|--help)
```

**Em `m`, substitua**

```bash
  wire                Testar Release pela rede isolada
HELP
```

**Por**

```bash
  wire                Testar Release pela rede isolada
  contract            Comparar OpenAPI e verificar o pacto local
HELP
```

```bash
# Máquina
./m contract
```

## Exercício · A balança passou a falar em quilos

Guarde antes uma cópia de `src/Shipping/Program.cs` fora da árvore do projeto. No arquivo da API, guarde `desk.Send(parcel)` em `label` e devolva `Results.Ok(label with { Grams = label.Grams / 1000 })`. Rode o contrato. Depois restaure o original.

**Resposta comentada.** O esquema continua aceitando um inteiro. Para 501 g o servidor agora envia zero. O cliente passou contra o simulador, mas a verificação do provedor encontra a diferença de valor. Se ambos os lados combinassem a mesma unidade errada, ainda precisaríamos da história da caixa e de uma medida conhecida para contestar o acordo.

**A seguir** · [Duas mãos na mesma caixa](10%20-%20Duas%20m%C3%A3os%20na%20mesma%20caixa.md)
