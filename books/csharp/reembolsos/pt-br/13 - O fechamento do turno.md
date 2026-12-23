# 13. O fechamento do turno

Paulo deixa a última prova para o fim da tarde. Um processo recebe requisições. Outro abre o arquivo do turno. Cada um tem a própria memória. Se desligarmos o computador de Lia, os dois ainda precisam concordar sobre o saldo.

Faça a conta antes de olhar a automação. Lia registra a 41 pelo celular. O arquivo repete a 41 e registra a 43. O celular repete a 43. Rui registra a 42. Quais códigos, valores e canais devem aparecer para Lia?

## Fixe os extremos do contrato

Inclua uma rota de prontidão para o ensaio identificar o servidor. A aplicação já prepara o banco ao iniciar. Esta rota indica que o processo responde. Ela não exercita todas as dependências a cada consulta.

### Quem responde se o servidor nem receber o pedido?

Lia abre a segunda via da 41 e sai do computador compartilhado. Rui digita o mesmo endereço. Suponha que uma cópia ainda válida possa ser usada só pela combinação de método e endereço. Quem vai perguntar ao banco de quem é a 41? A ordem inversa também interessa. Se Rui consultar primeiro, um 404 armazenado pode esconder a segunda via de Lia. O cabeçalho fictício `X-Operador` não tem as regras especiais de `Authorization`.

A [RFC 9111, seção 5.2.2.5](https://www.rfc-editor.org/rfc/rfc9111.html#section-5.2.2.5) define `no-store` na resposta. Escolhemos abrir mão do reaproveitamento em caches HTTP privados e compartilhados. `private` ainda permitiria guardar no navegador, e `no-cache` permitiria guardar e pedir validação antes de reutilizar. Para um catálogo de preços público essa segunda opção poderia economizar tráfego. Aqui preferimos pagar uma leitura a cada consulta.

Essa decisão pertence à API. Acrescente uma função que roda antes do destino da requisição. `StartsWithSegments` cobre o extrato e os comprovantes abaixo dele. O código define o cabeçalho antes que a resposta comece e chama `proximo` para a consulta seguir. A importação e o caso de uso continuam sem conhecer HTTP.

**Em `src/Api/Program.cs`, substitua**

```csharp
    Results.Problem(statusCode: 500, title: "Falha ao processar a operação.")
        .ExecuteAsync(contexto)));

app.MapPost("/despesas/{codigo:int}/reembolsos", (int codigo, HttpRequest req, Solicitar caso) =>
```

**Por**

```csharp
    Results.Problem(statusCode: 500, title: "Falha ao processar a operação.")
        .ExecuteAsync(contexto)));

app.Use(async (contexto, proximo) =>
{
    if (contexto.Request.Path.StartsWithSegments("/meus-reembolsos"))
        contexto.Response.Headers.CacheControl = "no-store";
    await proximo(contexto);
});

app.MapGet("/pronto", () => new { servico = "reembolsos" });

app.MapPost("/despesas/{codigo:int}/reembolsos", (int codigo, HttpRequest req, Solicitar caso) =>
```

**Arquivo `tests/Checks/ContratoTests.cs`**

```csharp
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

public class ContratoTests
{
    [Fact]
    public async Task IdentificaServidor()
    {
        using var host = new Cenario();
        using var http = host.CreateClient();
        var dados = await http.GetFromJsonAsync<JsonElement>("/pronto",
            TestContext.Current.CancellationToken);
        Assert.Equal("reembolsos", dados.GetProperty("servico").GetString());
    }

    [Fact]
    public async Task LeiturasPessoaisRecusamArmazenamento()
    {
        using var host = new Cenario();
        using var lia = host.Cliente();
        using var rui = host.Cliente("rui");
        var ct = TestContext.Current.CancellationToken;
        using var pedido = await lia.PostAsync("/despesas/41/reembolsos", null, ct);
        pedido.EnsureSuccessStatusCode();
        const string rota = "/meus-reembolsos/41/comprovante";
        using var extrato = await lia.GetAsync("/meus-reembolsos", ct);
        using var via = await lia.GetAsync(rota, ct);
        using var alheia = await rui.GetAsync(rota, ct);
        Assert.Equal(System.Net.HttpStatusCode.OK, extrato.StatusCode);
        Assert.Equal(System.Net.HttpStatusCode.OK, via.StatusCode);
        Assert.Equal(System.Net.HttpStatusCode.NotFound, alheia.StatusCode);
        foreach (var r in new[] { extrato, via, alheia })
            Assert.True(r.Headers.CacheControl?.NoStore is true);
    }

    [Fact]
    public async Task CorpoNaoAlteraValor()
    {
        using var host = new Cenario();
        using var http = host.Cliente();
        var ct = TestContext.Current.CancellationToken;
        using var r = await http.PostAsJsonAsync("/despesas/41/reembolsos",
            new { centavos = 1, operador = "rui" }, ct);
        r.EnsureSuccessStatusCode();
        var dados = await r.Content.ReadFromJsonAsync<JsonElement>(ct);
        Assert.Equal(4280, dados.GetProperty("centavos").GetInt32());
    }
}
```

```bash
# Máquina
./m only ContratoTests
./m build -warnaserror
./m test --no-build --minimum-expected-tests 70
```

Três casos novos completam 70. Na sua cópia de treino, mude apenas `"no-store"` para `"private"` e repita `./m only ContratoTests`. Os códigos 200, 200 e 404 continuam certos. A verificação de `NoStore` deve falhar. Restaure o valor e repita. Você provou o que a API instrui um cache a fazer. A fábrica de testes não reproduz um navegador, e essa diretiva não apaga cópias anteriores nem impede capturas de tela. Qualquer pessoa ainda pode assumir o nome de Lia neste laboratório.

O POST recebe a identidade simulada pelo cabeçalho e o código pela rota. Não usa o corpo, mesmo se alguém mandar outro valor. O arquivo, por sua vez, recusa campos desconhecidos. As entradas têm políticas de formato distintas e protegem o mesmo valor de negócio. Se o contrato HTTP precisar rejeitar explicitamente qualquer corpo, acrescente essa exigência ao adaptador e ajuste o teste de contrato.

## Publique dois executáveis para o ensaio local

`dotnet publish` vai preparar os binários dentro da imagem de compilação. Nenhum comando deste capítulo envia imagens a um registro. Limite o contexto aos arquivos necessários e deixe os diretórios de compilação da bancada fora da construção.

**Arquivo `.dockerignore`**

```text
**
!global.json
!src/
!src/**/
!src/**/*.csproj
!src/**/*.cs
**/bin/
**/obj/
!scripts/
!scripts/rede.sh
```

**Arquivo `Dockerfile`**

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS build
WORKDIR /work
COPY global.json .
COPY src/ src/
RUN dotnet publish src/Api -c Release -o /out/api \
    && dotnet publish src/Lote -c Release -o /out/lote

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16 AS base
WORKDIR /app
RUN mkdir /dados && chown "$APP_UID" /dados
ENV ArquivoReembolsos=/dados/ensaio.db

FROM base AS client
RUN apt-get update && apt-get install -y --no-install-recommends curl jq sqlite3 \
    && rm -rf /var/lib/apt/lists/*
COPY --from=build /out/lote .
COPY scripts/rede.sh .
USER $APP_UID
ENTRYPOINT ["bash", "rede.sh"]

FROM base AS api
COPY --from=build /out/api .
USER $APP_UID
ENTRYPOINT ["dotnet", "Api.dll"]
```

A etapa `build` publica os dois programas em Release. A base de execução prepara `/dados` com o usuário que vai usar o arquivo. A imagem `api` recebe a aplicação web. A imagem `client` recebe o importador e as ferramentas para fazer as requisições do ensaio. Cada processo roda sem privilégios. O SDK fica no estágio de construção.

**Arquivo `compose.rede.yaml`**

```yaml
services:
  api:
    build:
      context: .
      target: api
    environment:
      ASPNETCORE_HTTP_PORTS: 8080
    volumes:
      - dados:/dados
  client:
    build:
      context: .
      target: client
    depends_on: [api]
    volumes:
      - dados:/dados
volumes:
  dados:
networks:
  default:
    internal: true
```

A rede interna resolve `api` pelo nome do serviço. Dentro de `client`, localhost apontaria para o próprio cliente. Os dois montam o mesmo volume Docker local. SQLite precisa coordenar acessos ao mesmo arquivo. Esse arranjo de laboratório em um único computador não demonstra que seria seguro compartilhar um arquivo por uma rede de máquinas.

Ao fechar o turno, compare quatro lugares para a despesa de Rui. O pedido confirmado, o extrato e a segunda via devem mostrar os mesmos R$ 155,00. O carimbo do banco deve identificar Rui e o canal HTTP. Peça o comprovante como Lia e espere `404`. Volte ao extrato dela para verificar que nenhuma das três consultas deslocou dinheiro de uma pessoa para outra.

**Arquivo `scripts/rede.sh`**

```bash
#!/usr/bin/env bash
set -euo pipefail
base=http://api:8080
curl -fsS --retry 18 --retry-delay 1 --retry-connrefused --max-time 5 "$base/pronto" |
    jq -e '.servico == "reembolsos"'

post() {
    local codigo=$1 pessoa=$2 esperado=$3 status
    status=$(curl -sS --max-time 8 -X POST -H "X-Operador: $pessoa" \
        -o /tmp/resposta -w '%{http_code}' "$base/despesas/$codigo/reembolsos")
    echo "$codigo $status"
    test "$status" = "$esperado"
}

comprovante() {
    local pessoa=$1 codigo=$2 esperado=$3
    local -a via
    curl -fsS --max-time 8 -H "X-Operador: $pessoa" -o /tmp/via \
        "$base/meus-reembolsos/$codigo/comprovante"
    mapfile -t via </tmp/via
    test "${#via[@]}" = 1
    test "${via[0]}" = "$esperado"
}

post 41 "" 401
post 41 rui 403
post 41 lia 200
jq -e '.centavos == 4280' /tmp/resposta
printf '%s\n' '{"despesa":41}' '{"despesa":43}' >"/tmp/turno A.jsonl"
rc=0
dotnet Lote.dll lia "/tmp/turno A.jsonl" >/tmp/saida || rc=$?
test "$rc" = 3
mapfile -t linhas </tmp/saida
test "${#linhas[@]}" = 2
test "${linhas[0]}" = '1 41 Repetido'
test "${linhas[1]}" = '2 43 Registrado'
post 43 lia 409
post 42 rui 200
jq -e '.codigo==42 and .centavos==15500' /tmp/resposta
post 42 rui 409
curl -fsS --max-time 8 -H 'X-Operador: rui' "$base/meus-reembolsos" |
    jq -e 'map([.codigo,.centavos,.canal]) == [[42,15500,"Http"]]'
comprovante rui 42 'Despesa 42 | R$ 155,00'
test "$(curl -sS --max-time 8 -o /dev/null -w '%{http_code}' -H 'X-Operador: lia' \
    "$base/meus-reembolsos/42/comprovante")" = 404
curl -fsS -H 'X-Operador: lia' "$base/meus-reembolsos" |
    jq -e 'map([.codigo,.centavos,.canal]) == [[41,4280,"Http"],[43,870,"Arquivo"]]'
test "$(sqlite3 -readonly "$ArquivoReembolsos" \
    'SELECT operador,canal FROM auditoria WHERE codigo=42')" = 'rui|Http'
comprovante lia 41 'Despesa 41 | R$ 42,80'
comprovante lia 43 'Despesa 43 | R$ 8,70'
echo 'Uma vez por despesa, nas duas direções.'
```

`depends_on` ordena a partida e o cliente volta a consultar a rota de prontidão enquanto o servidor inicializa. A função `post` lê o código sem tratar automaticamente todo 4xx como falha. A execução de lote captura o 3 esperado. O Bash lê o relatório em uma lista com `mapfile -t`, retirando a quebra de linha no fim de cada item. Conferimos a quantidade e depois cada posição. Procurar uma linha isolada aceitaria tanto um relatório invertido quanto um comprovante com a linha certa seguida de outra despesa. Cada comprovante precisa ter exatamente uma linha. Se o importador devolver zero diante da repetição, o ensaio precisa falhar.

Execute o bloco inteiro na raiz da sua cópia. O SDK fornece um identificador novo para cada ensaio. Guarde o nome impresso até confirmar a limpeza.

```bash
# Máquina
(
  set -eu
  id=$(docker run --rm --network none --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid)
  project="reembolsos-ensaio-${id:?}"
  echo "Ensaio $project"
  trap 'docker compose -p "$project" -f compose.rede.yaml down --volumes --rmi local' EXIT
  docker compose -p "$project" -f compose.rede.yaml up --build --abort-on-container-exit --exit-code-from client
)
```

`-p` separa os recursos do ensaio dos de estudo e `-f` escolhe a composição. A saída de `client` encerra os serviços e determina o resultado. Ao sair do bloco, a ação registrada com `trap` remove os containers, a rede, o volume descartável e as imagens locais do ensaio sem etiquetas personalizadas.

Confira “Uma vez por despesa, nas duas direções.” e código zero no bloco. Lia tem dois lançamentos. Os 4.280 centavos da 41 e os 870 da 43 somam R$ 51,50. Rui não entra na conta dela. O comprovante da 43 precisa dizer R$ 8,70.

Imagine que a 41 apareça com 870 centavos e a 43 com 4.280. A soma ainda dá R$ 51,50. Por isso o cliente compara as linhas completas, na ordem prevista, e lê os dois comprovantes de Lia. Também confere o extrato de Rui, seu recibo de R$ 155,00 e o 404 quando Lia tenta obter a via dele. A consulta somente para leitura do `sqlite3` verifica diretamente se o operador da 42 é Rui e o canal é `Http`. Essa prova conhece a tabela por dentro. O contrato público do extrato deliberadamente esconde o operador.

## Repita com isolamento

**Em `m`, substitua**

```bash
    mapa) fixed "$@"; dev dotnet test --project tests/Checks --filter-class MapaTests --output Detailed --minimum-expected-tests 6 ;;
    watch) fixed "$@"; dev dotnet watch --project src/Api run --no-launch-profile -- --urls http://0.0.0.0:5570 ;;
    help|-h|--help)
        cat <<'HELP'
```

**Por**

```bash
    mapa) fixed "$@"; dev dotnet test --project tests/Checks --filter-class MapaTests --output Detailed --minimum-expected-tests 6 ;;
    watch) fixed "$@"; dev dotnet watch --project src/Api run --no-launch-profile -- --urls http://0.0.0.0:5570 ;;
    wire) fixed "$@"
        id=$(docker run --rm --network none --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid)
        project="reembolsos-rede-${id:?}"
        echo "Ensaio $project" >&2
        lab() { docker compose -p "$project" -f compose.rede.yaml "$@"; }
        trap 'lab down --volumes --rmi local' EXIT
        lab up --build --abort-on-container-exit --exit-code-from client ;;
    help|-h|--help)
        cat <<'HELP'
```

**Em `m`, substitua**

```bash
  mapa                 Verificar as fronteiras internas
  watch                Executar a API com recarga na porta interna 5570
HELP
        ;;
```

**Por**

```bash
  mapa                 Verificar as fronteiras internas
  watch                Executar a API com recarga na porta interna 5570
  wire                 Conferir os dois processos em Release
HELP
        ;;
```

O atalho também imprime o nome exclusivo do ensaio. A função `lab` usa o mesmo nome para iniciar e encerrar. A ação em `EXIT` pede a limpeza ao sair. Se uma interrupção brusca impedir a limpeza, confira `docker compose ls` antes de mexer em um ensaio específico.

```bash
# Máquina
./m help
./m wire
```

## Exercício · A implementação esquecida

Volte apenas a ligação de `IEmissor` em `Program.cs` para `Simples`. Execute `./m only EmitirTests` e depois `./m only FormatoTests`. Quais testes distinguem “existe um novo emissor” de “a API está usando o novo emissor”?

**Resposta comentada.** A segunda via ainda existe e os dois formatadores continuam funcionando isoladamente. Duas verificações passam pela API e encontram o texto anterior. Em `EmitirTests.BaixaSemPagarDeNovo`, o recibo de Rui traz `15500 centavos` em vez de `R$ 155,00`. Em `FormatoTests.HostEscolheuNovoFormato`, o de Lia traz `4280 centavos` em vez de `R$ 42,80`. Os testes que instanciam diretamente os formatadores continuam verdes porque não consultam a escolha feita em `Program.cs`. Restaure `DecimalBrasileiro` e confira a suíte.

```bash
# Máquina
./m test
./m down
```

A parada preserva o volume `perfil` da bancada. Para voltar, use `./m up` e `./m watch` com o mesmo nome de projeto. Para descartar **todos os dados fictícios e o cache** desse projeto, confira o nome primeiro e só então use `docker compose down --volumes`.

## A decisão que fica com você

O financeiro quer reembolsos parciais. Em quatro linhas, identifique a regra que deixa de valer, diga quem decide se ainda há saldo, escolha a chave de uma tentativa e proponha uma disputa capaz de derrubar seu desenho.

**Pista opcional.** Compare uma tentativa de R$ 30 reenviada por engano com dois pedidos legítimos de R$ 30 cada. Que informação permite distinguir as histórias?

Uma resposta possível começa conservando o identificador da despesa e dando a cada solicitação um identificador estável. A regra passa a limitar a soma ao valor aprovado. Duas solicitações de R$ 30 podem ler ao mesmo tempo o saldo de R$ 42,80. O armazenamento precisa proteger a atualização de saldo junto do lançamento. Uma chave por solicitação impede repetições da mesma solicitação, mas sozinha não impede que duas solicitações diferentes excedam o saldo.

Compare o alcance dessa mudança ao da troca do comprovante. Uma alteraria domínio, persistência e contratos de entrada. A outra custou dois arquivos de produção. Essa diferença é uma evidência melhor para defender as fronteiras do projeto do que o número de pastas na solução.

[Voltar ao sumário](Sum%C3%A1rio.md)
