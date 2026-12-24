# 13. A estreia em três servidores

Você está ao lado de Lia quando o segundo guichê abre. Há duas APIs com memórias separadas e o mesmo banco. Uma terceira API ficará desligada até a restauração. Se a venda só funcionava por causa do `lock` do primeiro capítulo, vamos descobrir agora.

## A diferença entre zero e silêncio

Um cliente novo enviou lugar e operação, mas esqueceu `esperada`. Um inteiro assume zero por padrão. Para uma sessão vazia, o pedido incompleto poderia funcionar como uma decisão consciente de aceitar a versão inicial. Aplique ao contrato HTTP a mesma opção de [desserialização](https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/required-properties) usada no leitor de eventos.

### Uma operação, duas cadeiras no mesmo campo

E se o guichê mandar `"lugar":2,"lugar":3` na mesma compra? Ambas as cadeiras estão disponíveis. Uma regra que só exige a presença do campo pode deixar o último valor lido substituir o primeiro. A versão e o identificador da operação podem até bater com o recibo. Ainda assim, como você explicaria à cliente por que a cadeira 2 ficou livre?

No .NET 10, [`AllowDuplicateProperties`](https://learn.microsoft.com/en-us/dotnet/api/system.text.json.jsonserializeroptions.allowduplicateproperties?view=net-10.0) aceita duplicatas por padrão. Vamos recusar esse pedido na leitura HTTP. A configuração abaixo vale para os corpos JSON consumidos por estas Minimal APIs. A decisão precisa vir cedo. Ao receber um `Pedido`, a bilheteria já tem um único inteiro. E mesmo que alguém enviasse o documento original direto ao PostgreSQL, [`jsonb` preservaria só o último valor da chave](https://www.postgresql.org/docs/18/datatype-json.html). Neste projeto, o banco recebe o fato produzido pela bilheteria.

O teste vai construir a primeira mensagem como texto. Serializar um `Pedido` correto desde o início perderia o defeito que queremos observar. Depois do 400, onde procurar uma venda indevida? A projeção ainda pode mostrar quatro cadeiras livres mesmo depois de uma venda. Consulte os eventos, corrija o corpo e tente a mesma operação na mesma sessão.

**Em `src/Api/Program.cs`, substitua**

```csharp
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton(_ => Banco.Abrir(builder.Configuration["Dados"] ?? "ingressos"));
builder.Services.AddSingleton<Banco>();
```

**Por**

```csharp
var builder = WebApplication.CreateBuilder(args);
builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.RespectRequiredConstructorParameters = true;
    o.SerializerOptions.AllowDuplicateProperties = false;
    o.SerializerOptions.UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow;
});
builder.Services.AddSingleton(_ => Banco.Abrir(builder.Configuration["Dados"] ?? "ingressos"));
builder.Services.AddSingleton<Banco>();
```

**Arquivo `tests/Checks/ContratoTests.cs`**

```csharp
using System.Net;
using System.Net.Http.Json;
using Xunit;

public class ContratoTests
{
    [Fact]
    public async Task CancelamentoComCampoDoEvento()
    {
        await using var app = new Ensaio();
        using var http = app.CreateClient();
        await using var fonte = Banco.Abrir("provas");
        var banco = new Banco(fonte);
        var ct = TestContext.Current.CancellationToken;
        var sessao = Guid.NewGuid();
        var op = Guid.NewGuid();
        var alvo = Guid.NewGuid();
        var rota = $"/sessoes/{sessao}/comandos";
        var engano = new { operacao = op, lugar = 3, esperada = 0, cancelada = alvo };
        using var duvida = await http.PostAsJsonAsync(rota, engano, ct);
        Assert.Equal(HttpStatusCode.BadRequest, duvida.StatusCode);
        Assert.Empty(await banco.Listar(sessao, ct));

        using var correto = await http.PostAsJsonAsync(rota, new Pedido(op, 3, 0, alvo), ct);
        Assert.Equal(HttpStatusCode.Conflict, correto.StatusCode);
        Assert.Empty(await banco.Listar(sessao, ct));
    }

    [Fact]
    public async Task LugarDuplicadoNaoReserva()
    {
        await using var app = new Ensaio();
        using var http = app.CreateClient();
        await using var fonte = Banco.Abrir("provas");
        var banco = new Banco(fonte);
        var ct = TestContext.Current.CancellationToken;
        var sessao = Guid.NewGuid();
        var op = Guid.NewGuid();
        var rota = $"/sessoes/{sessao}/comandos";
        var json = $$"""{"operacao":"{{op}}","esperada":0,"lugar":2,"lugar":3}""";
        using var corpo = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
        using var duvida = await http.PostAsync(rota, corpo, ct);
        Assert.Equal(HttpStatusCode.BadRequest, duvida.StatusCode);
        Assert.Empty(await banco.Listar(sessao, ct));

        var pedido = new Pedido(op, 2, 0);
        using var certo = await http.PostAsJsonAsync(rota, pedido, ct);
        Assert.Equal(HttpStatusCode.OK, certo.StatusCode);
        Assert.Equal(new Recibo(op, 1), await certo.Content.ReadFromJsonAsync<Recibo>(ct));
        Assert.Equal(new Fato(1, op, 2, null), Assert.Single(await banco.Listar(sessao, ct)));
    }

    [Theory]
    [InlineData("""{"operacao":"625c3f6c-0a34-42d2-b568-96f8adb35e22","lugar":3}""")]
    [InlineData("""{"lugar":3,"esperada":0}""")]
    [InlineData("""{"operacao":"625c3f6c-0a34-42d2-b568-96f8adb35e22","esperada":0}""")]
    public async Task CamposObrigatorios(string json)
    {
        await using var app = new Ensaio();
        using var http = app.CreateClient();
        using var corpo = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
        var r = await http.PostAsync($"/sessoes/{Guid.NewGuid()}/comandos",
            corpo, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }
}
```

```bash
# Máquina
./m build -warnaserror
./m only ContratoTests
./m test --no-build --minimum-expected-tests 52
```

Os três campos obrigatórios precisam aparecer. `Cancelar` tem valor padrão e continua opcional. Desative temporariamente `RespectRequiredConstructorParameters` em `Program.cs` e repita `./m only ContratoTests`. A omissão da versão em `CamposObrigatorios` revela o problema. Restaure a opção.

Agora troque apenas `AllowDuplicateProperties` para `true` e repita o filtro. `LugarDuplicadoNaoReserva` deve receber 200 onde esperava 400. Volte para `false`, compile e confirme as 52 aprovações. Com a proteção restaurada, o histórico permanece vazio até a correção e só então contém o fato da cadeira 2 na versão 1. A regra trata a ambiguidade dentro do documento. Dois documentos válidos com a mesma operação e escolhas diferentes continuam dependendo da comparação com o fato anterior.

**E se o cliente usar o vocabulário do histórico?** No evento, `cancelada` identifica a compra liberada. No pedido, o campo que solicita a liberação é `cancelar`. Se o servidor ignorasse o campo desconhecido, sobraria um pedido de reserva. Em uma sala vazia o guichê venderia o lugar que alguém tentou liberar.

Retire temporariamente só a atribuição de `UnmappedMemberHandling` e rode `./m only ContratoTests`. Em `CancelamentoComCampoDoEvento`, espere 200 onde deveria aparecer 400. Restaure a linha e repita. Agora o campo desconhecido gera 400 sem gravar. Com `cancelar` escrito corretamente, o servidor consegue ler o pedido e devolve 409 porque a compra ainda não existe. A sessão continua sem eventos. Recusar campos extras exige coordenar novos nomes com quem usa a API. Esta escolha vale para o contrato HTTP deste laboratório.

## O processo que atende de verdade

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
```

**Arquivo `Dockerfile`**

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS build
WORKDIR /work
COPY global.json .
COPY src/ src/
RUN dotnet publish src/Api -c Release -o /out

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16
WORKDIR /app
COPY --from=build /out .
USER $APP_UID
ENTRYPOINT ["dotnet", "Api.dll"]
```

O SDK compila em Release. A etapa final leva o resultado para a imagem de execução e escolhe um usuário sem privilégios. A lista de inclusão mantém `.env`, testes e binários locais fora do contexto útil da compilação. Quem vai enviar HTTP é uma sonda com as ferramentas da bancada.

**Arquivo `compose.rede.yaml`**

```yaml
x-api: &api
  build: .
  environment: &env
    ASPNETCORE_ENVIRONMENT: Laboratorio
    ASPNETCORE_HTTP_PORTS: "8080"
    BANCO_CHAVE: ${BANCO_CHAVE:-}
    Dados: ingressos

services:
  db:
    image: postgres:18.7-alpine
    environment:
      POSTGRES_USER: aluno
      POSTGRES_DB: ingressos
      POSTGRES_PASSWORD: ${ADMIN_CHAVE:-}
      BANCO_CHAVE: ${BANCO_CHAVE:-}
    volumes:
      - dados:/var/lib/postgresql
      - ./db/inicio.sql:/docker-entrypoint-initdb.d/01.sql:ro
    healthcheck:
      test: ["CMD", "pg_isready", "-h", "127.0.0.1", "-U", "aluno", "-d", "ingressos"]
      interval: 2s
      timeout: 4s
      retries: 40
  a: *api
  b: *api
  c:
    <<: *api
    environment:
      <<: *env
      Dados: restauro
  sonda:
    build: ./dev
networks:
  default:
    internal: true
volumes:
  dados:
```

`a` e `b` usam `ingressos`. A âncora YAML compartilha a configuração. `c` substitui só o nome do banco por `restauro`. A rede interna dispensa portas publicadas. A porta 8080 se repete porque cada processo tem o próprio endereço.

## Escreva o ensaio como uma investigação

Antes de copiar o roteiro, anote o resultado esperado de cada fase.

1. Dois pedidos concorrentes com chaves diferentes e a mesma versão produzem um 200 e um 409. Não importa qual processo vence.
2. Repetir o vencedor no outro servidor produz o mesmo recibo. Antes de projetar, exigir a versão 1 acusa atraso.
3. Cancelar e reservar novamente leva à posição 3. Na posição 2 todos os lugares estavam livres. Agora falta o 3.
4. Ao restaurar **somente eventos** em outro banco, o mapa começa em zero. Depois da reconstrução esperamos versão 3, duas reservas, um cancelamento e pico de uma ocupação.

**Arquivo `scripts/rede.sh`**

```bash
#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
chave() {
    docker run --rm --network none mcr.microsoft.com/dotnet/sdk:10.0.405 cat /proc/sys/kernel/random/uuid
}
rede=$(chave)
export COMPOSE_PROJECT_NAME="ingressos-rede-${rede:?}"
echo "Ensaio $COMPOSE_PROJECT_NAME"
BANCO_CHAVE=$(chave)
ADMIN_CHAVE=$(chave)
export BANCO_CHAVE ADMIN_CHAVE
lab() { docker compose -f compose.rede.yaml "$@"; }
sonda() { lab exec -T sonda "$@"; }
banco() { lab exec -T db "$@"; }
sql() { banco psql -v ON_ERROR_STOP=1 -U aluno -d "$@"; }
assinatura() {
    sql "$1" -c 'COPY (SELECT * FROM eventos ORDER BY sessao, versao) TO STDOUT' |
        banco sha256sum
}
trap 'lab down --volumes --rmi local' EXIT

lab up -d --build --wait db sonda
sql ingressos < db/leitura.sql
lab up -d --build a b
test "$(lab exec -T a id -u)" != 0
id=$(sonda cat /proc/sys/kernel/random/uuid)
esperar() {
    sonda curl -fsS --retry 40 --retry-delay 1 --retry-connrefused \
        "http://$1:8080/sessoes/$id" >/dev/null
}
esperar a
esperar b

sonda bash -seu -- "$id" <<'BASH'
set -o pipefail
a="http://a:8080/sessoes/$1"
b="http://b:8080/sessoes/$1"
cd "$(mktemp -d)"
reservar() {
    jq -nc --arg op "$(cat /proc/sys/kernel/random/uuid)" \
        '{operacao:$op, lugar:3, esperada:0}' > "$1.json"
    curl -sS -o "$1.out" -w '%{http_code}\n' --json "@$1.json" "$2/comandos" > "$1.status"
}
reservar um "$a" & p=$!
reservar dois "$b" & q=$!
wait "$p"
wait "$q"
test "$(sort *.status)" = $'200\n409'
ganhou=um
outro=$b
if grep -q 200 dois.status; then ganhou=dois; outro=$a; fi
curl -fsS --json "@$ganhou.json" "$outro/comandos" > repetido
cmp repetido "$ganhou.out"
op=$(jq -r .operacao repetido)
jq -e '.versao==1' repetido
test "$(curl -sS -o atraso -w '%{http_code}' "$b?minima=1")" = 409
jq -e '.atual==0 and .minima==1' atraso
curl -fsS -X POST "$b/projetar" | jq -e '.livres==[1,2,4]'
curl -fsS "$a?minima=1" | jq -e '.versao==1 and .livres==[1,2,4]'
jq -nc --arg op "$(cat /proc/sys/kernel/random/uuid)" --arg alvo "$op" \
    '{operacao:$op, lugar:3, esperada:1, cancelar:$alvo}' > cancelar
curl -fsS --json @cancelar "$a/comandos" | jq -e '.versao==2'
jq -nc --arg op "$(cat /proc/sys/kernel/random/uuid)" \
    '{operacao:$op, lugar:3, esperada:2}' > nova
curl -fsS --json @nova "$b/comandos" | jq -e '.versao==3'
curl -fsS -X POST "$a/projetar" | jq -e '.versao==3 and .livres==[1,2,4]'
curl -fsS "$b/versoes/2" | jq -e '.mapa.livres==[1,2,3,4]'
echo '200 + 409, recibo repetido, cancelamento e nova reserva'
BASH

test "$(sql ingressos -Atc 'SELECT count(*) FROM eventos')" = 3
antes=$(assinatura ingressos)
banco pg_dump -U aluno -Fc -t eventos ingressos |
    banco sh -ec 'cat > /tmp/eventos.dump'
banco createdb -U aluno restauro
banco pg_restore -U aluno -e -d restauro /tmp/eventos.dump
sql restauro < db/leitura.sql
depois=$(assinatura restauro)
test "$antes" = "$depois"
lab up -d --build c
esperar c
url="http://c:8080/sessoes/$id"
sonda curl -fsS "$url" | sonda jq -e '.versao==0'
sonda curl -fsS -X POST "$url/reconstruir" | sonda jq -e '.versao==3 and .livres==[1,2,4]'
sonda curl -fsS "$url/versoes/3" | sonda jq -e '.reservas==2 and .cancelamentos==1 and .pico==1'
depois=$(assinatura restauro)
test "$antes" = "$depois"
depois=$(assinatura ingressos)
test "$antes" = "$depois"
echo 'Três eventos idênticos nos dois bancos e mapa refeito'
```

Leia o arquivo em duas passagens. Até `BASH`, procure quem compara as respostas. A sonda envia as requisições na rede Docker, aguarda os dois processos e escolhe o vencedor pelo código HTTP. As verificações com `jq -e` falham se a condição for falsa. Depois, acompanhe os dados. [pg_dump e pg_restore](https://www.postgresql.org/docs/18/backup-dump.html) transferem a tabela para outro banco do mesmo servidor. O papel `caixa` já existe nesse cluster. Num destino independente, também seria preciso preparar papéis e permissões.

A assinatura cobre uma exportação ordenada de todos os campos dos eventos. Conferimos o destino antes e depois da reconstrução e a origem no fim. A combinação detecta alterações que o mapa final sozinho deixaria passar. O exercício não simula a perda do servidor inteiro e não substitui cópias de segurança externas.

```bash
# Máquina
bash scripts/rede.sh
```

O ensaio cria um projeto Compose temporário, com chaves e volume próprios. O `trap` desmonta só essa rede de ensaio e seus recursos ao sair. Durante a inicialização podem aparecer tentativas de conexão antes de o servidor responder. Espere as duas confirmações e a saída com sucesso. Se parar antes do recibo, examine a disputa e o JSON. Se parar após o recibo, investigue a restauração, as permissões e a assinatura.

**Em `m`, substitua**

```bash
        dev dotnet test --project tests/Checks --filter-class "$1" --minimum-expected-tests 1 ;;
    watch) fixed "$@"; dev env StaticWebAssetsEnabled=false DOTNET_WATCH_SUPPRESS_BROWSER_REFRESH=1 dotnet watch --project src/Api run --no-launch-profile -- --urls http://0.0.0.0:5600 ;;
    help|-h|--help)
        cat <<'HELP'
```

**Por**

```bash
        dev dotnet test --project tests/Checks --filter-class "$1" --minimum-expected-tests 1 ;;
    watch) fixed "$@"; dev env StaticWebAssetsEnabled=false DOTNET_WATCH_SUPPRESS_BROWSER_REFRESH=1 dotnet watch --project src/Api run --no-launch-profile -- --urls http://0.0.0.0:5600 ;;
    rede) fixed "$@"; bash scripts/rede.sh ;;
    help|-h|--help)
        cat <<'HELP'
```

**Em `m`, substitua**

```bash
  only Classe         Executar uma classe e exigir pelo menos um teste
  watch               Recarregar a API na porta 5600
HELP
        ;;
```

**Por**

```bash
  only Classe         Executar uma classe e exigir pelo menos um teste
  watch               Recarregar a API na porta 5600
  rede                Ensaiar disputa e restauração em rede isolada
HELP
        ;;
```

```bash
# Máquina
./m rede
./m down
```

Procure “200 + 409, recibo repetido, cancelamento e nova reserva” e “Três eventos idênticos nos dois bancos e mapa refeito”. O volume da bancada de estudo sobrevive ao `down`.

## A decisão de Lia

Para uma bilheteria que só quer a ocupação atual, uma tabela de reservas com restrições e transações pode resolver tudo com bem menos trabalho. Aqui Lia também precisava explicar decisões passadas, consultar cortes e recuperar uma tela sem confiar nela. O custo aparece nos leitores de formatos antigos, na coordenação de projetores e na disciplina de preservar o histórico.

**Último exercício.** Lia quer aceitar a seleção de dois lugares juntos. Esboce um evento único contendo o conjunto ou um lote atômico com duas posições. Explique qual versão irá no recibo, como uma repetição encontra o resultado e em que instante o projetor pode mostrar o par. Se o público puder ver meia reserva, ainda falta uma decisão no seu desenho.

**Compare depois de responder.** Para duas cadeiras da mesma sessão eu começaria com um único evento de reserva conjunta. Verificaria ambas antes de propor o fato, rejeitaria números repetidos e gravaria o conjunto ordenado em um novo formato. O recibo apontaria para uma única posição. O projetor aplicaria os dois lugares no mesmo passo. A comparação de uma repetição teria de incluir o conjunto completo. Uma condição para mudar de ideia seria a exigência de cancelar ou transferir cada ingresso com identidade própria. Nesse caso, investigaria um lote indivisível para a gravação e para a leitura, com uma chave comum e um recibo que indicasse o fim do lote.

Escreva uma recomendação de quatro linhas para Lia. Identifique o risco, escolha uma estratégia, cite uma prova que executou e diga qual requisito faria você reconsiderar. O teste decisivo seria disputar dois pares com uma cadeira em comum e verificar que o par perdedor não deixou nenhuma reserva parcial.

[Voltar ao sumário](Sum%C3%A1rio.md)
