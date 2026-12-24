# 11. A prova em uma rede isolada

Na bancada, o editor, a recarga e o SDK dividem o ambiente. A equipe quer saber se a correção sobrevive ao empacotamento. Vamos medir a mesma busca em uma imagem Release com CPU e memória limitadas e conferir o código de saída ao parar.

## Fixe o que entra na imagem

A seleção de arquivos exclui senhas locais, testes e saídas anteriores. A primeira etapa publica a aplicação. A imagem final recebe o runtime, executa a DLL como usuário sem privilégios e recebe diretamente o sinal de parada.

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

Uma rede interna reúne a API, um banco novo, a sonda e o gerador. A sonda usa nossas ferramentas de desenvolvimento em outro contêiner. Sem portas publicadas, o endereço da aplicação é `http://api:8080` dentro dessa rede. A API tem uma CPU e 384 MiB. Os demais serviços compartilham o computador. O cache fica desligado.

**Arquivo `compose.rede.yaml`**

```yaml
services:
  db:
    image: postgres:18.7-alpine
    environment:
      POSTGRES_USER: aluno
      POSTGRES_DB: vitrine
      POSTGRES_PASSWORD: ${BANCO_CHAVE:-}
    volumes:
      - dados:/var/lib/postgresql
      - ./db/inicio.sql:/docker-entrypoint-initdb.d/01.sql:ro
    healthcheck:
      test: ["CMD", "pg_isready", "-h", "127.0.0.1", "-U", "aluno", "-d", "vitrine"]
      interval: 2s
      timeout: 4s
      retries: 40
  api:
    build: .
    environment:
      ASPNETCORE_HTTP_PORTS: "8080"
      BANCO_CHAVE: ${BANCO_CHAVE:-}
      Dados: vitrine
      Cache: "off"
      Lote: ${LOTE:-true}
    stop_grace_period: 12s
    cpus: 1.0
    mem_limit: 384m
  sonda:
    build: ./dev
  carga:
    image: grafana/k6:2.4.0
    profiles: [medir]
    environment:
      ALVO: http://api:8080
      K6_NO_USAGE_REPORT: "true"
    volumes:
      - ./carga:/scripts:ro
    command: ["run", "--quiet", "/scripts/busca.js"]
networks:
  default:
    internal: true
volumes:
  dados:
```

## Recuse uma configuração inválida

Os testes percorrem os três modos de cache e verificam que um erro de grafia impede a partida. Para reproduzir o limite de recursos e o comportamento do processo precisamos ainda executar a imagem.

**Arquivo `tests/Checks/PerfilTests.cs`**

```csharp
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.StackExchangeRedis;
using Microsoft.Extensions.DependencyInjection;
using System.Net.Http.Json;
using Xunit;

public class PerfilTests
{
    private sealed class Contador : IEstoque
    {
        public int Chamadas { get; private set; }
        public Task<Posicao[]> Disponiveis(Posicao[] pedido, CancellationToken ct)
        {
            Chamadas++;
            return Task.FromResult(pedido);
        }
    }

    [Theory]
    [InlineData("off")]
    [InlineData("local")]
    [InlineData("redis")]
    public async Task Configuracao(string modo)
    {
        var estoque = new Contador();
        var prefixo = $"perfil:{Guid.NewGuid()}:";
        WebApplicationFactory<Program> Servidor() =>
            new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
            {
                b.UseSetting("Dados", "provas").UseSetting("Cache", modo).UseSetting("Lote", "true");
                b.ConfigureServices(s =>
                {
                    s.AddSingleton<IEstoque>(estoque);
                    s.PostConfigure<RedisCacheOptions>(o => o.InstanceName = prefixo);
                });
            });

        var ct = TestContext.Current.CancellationToken;
        var esperado = await new Amostra().Ler(2, ct);
        async Task Buscar(HttpClient http) =>
            Assert.Equal(esperado, await http.GetFromJsonAsync<Item[]>("/busca/2", ct));

        using var a = Servidor();
        using var cliente = a.CreateClient();
        await Buscar(cliente);
        Assert.Equal(1, estoque.Chamadas);
        await Buscar(cliente);
        Assert.Equal(modo == "off" ? 2 : 1, estoque.Chamadas);

        var redis = a.Services.GetService<IDistributedCache>();
        Assert.Equal(modo == "redis", redis is RedisCache);
        const string chave = "provas:busca:v1:2";
        try
        {
            if (modo == "redis")
            {
                using var prazo = CancellationTokenSource.CreateLinkedTokenSource(ct);
                prazo.CancelAfter(TimeSpan.FromSeconds(5));
                while (await redis!.GetAsync(chave, prazo.Token) is null)
                    await Task.Delay(25, prazo.Token);
            }
            using var b = Servidor();
            using var vizinho = b.CreateClient();
            await Buscar(vizinho);
            Assert.Equal(modo switch { "off" => 3, "local" => 2, _ => 1 }, estoque.Chamadas);
        }
        finally
        {
            if (modo == "redis") await redis!.RemoveAsync(chave, CancellationToken.None);
        }
    }

    [Fact]
    public void FalhaAoIniciar()
    {
        using var host = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
            b.UseSetting("Dados", "provas").UseSetting("Cache", "redsi"));
        var erro = Assert.Throws<InvalidOperationException>(() => host.CreateClient());
        Assert.Contains("Modo de cache", erro.Message);
    }
}
```

```bash
# Máquina
./m only PerfilTests
./m test
```

Espere 41 casos. O teste troca o simulador por um contador e usa a base de provas com o lote ligado. Uma ida ao estoque já atende aos cinco produtos. Antes de conferir os números, preveja quantas vezes o estoque será chamado ao repetir a busca no mesmo servidor e depois consultar um vizinho.

| Modo | Primeira busca | Após a repetição | Após consultar o vizinho |
| --- | --- | --- | --- |
| `off` | 1 | 2 | 3 |
| `local` | 1 | 1 | 2 |
| `redis` | 1 | 1 | 1 |

Os totais são acumulados. As duas instâncias de teste usam o mesmo contador e têm memórias locais distintas. `PostConfigure` altera o prefixo depois da configuração da aplicação. Cada teste ganha um prefixo exclusivo e o compartilha com seu vizinho. Esperamos a chave aparecer no Redis por até cinco segundos, porque a escrita pode terminar depois da resposta. O bloco `finally` remove essa chave ao encerrar a experiência.

Em uma cópia, comente a linha que chama `UsarRedis()` em `Program.cs`. A resposta ainda pode trazer os produtos certos. Espere que o caso `redis` detecte a falta do serviço distribuído. Restaure a linha e repita a prova. O ensaio de rede usa apenas PostgreSQL e a configuração `off`.

## Automatize um ensaio que sempre limpa o próprio ambiente

Leia o roteiro antes de salvar. Ele lê um identificador aleatório em um contêiner temporário para criar um nome de projeto por execução e registra a limpeza com `trap`. `lab` fixa o arquivo Compose. `sonda` encaminha os argumentos ao terminal interno. O ambiente descartável recebe outra senha para o banco.

`implantar` recria a API, aguarda prontidão e aquece ambas as lojas. `medir` isola o código de saída do k6. A execução antiga **precisa** reproduzir a violação de latência, com dados corretos, cinco das cinquenta buscas na segunda loja e nenhuma iteração perdida. Uma falha de DNS não serve como demonstração. A segunda execução precisa passar.

Suponha que cinco das cinquenta respostas corretas demorem 1.200 ms e as demais, 20 ms. O p95 geral e a fração de boas mudam se transferirmos os cinco atrasos da segunda loja para a primeira? Não. Por isso `medir` exige `atrasos2=5` junto com `boas=0.9` na versão lenta. Esses cinco atrasos consomem todas as buscas fora do prazo. Qualquer atraso na primeira loja pede investigação. Em lote, espere todas as buscas boas. Na candidata lenta, as duas lojas têm conteúdo correto. A primeira tem todas as buscas boas e a segunda, nenhuma. Com o lote ativado, confira as quatro taxas iguais a 1.

Se o ensaio falhar, `limpar` tenta localizar a API mesmo que já tenha parado. Antes de remover a bancada, registra o estado, o código de saída e o indicador de encerramento por falta de memória. Guarde as linhas úteis do terminal. Um erro ao ler o estado não impede a limpeza.

**Arquivo `scripts/rede.sh`**

```bash
#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
id=$(docker run --rm --network none --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid)
export COMPOSE_PROJECT_NAME="vitrine-rede-${id:?}"
echo "Ensaio $COMPOSE_PROJECT_NAME"
BANCO_CHAVE=$(docker run --rm --network none mcr.microsoft.com/dotnet/sdk:10.0.405 cat /proc/sys/kernel/random/uuid)
export BANCO_CHAVE
lab() { docker compose -f compose.rede.yaml "$@"; }
limpar() {
    local rc=$? id
    if (( rc != 0 )); then
        id=$(lab ps -a -q api) || id=
        if [[ -n "$id" ]]; then
            docker inspect -f 'API estado={{.State.Status}} saída={{.State.ExitCode}} OOMKilled={{.State.OOMKilled}}' "$id" >&2 || :
        fi
    fi
    lab down --volumes --rmi local
}
trap limpar EXIT
sonda() { lab exec -T sonda "$@"; }
preco() {
    sonda curl -fsS --max-time 5 http://api:8080/busca/2 |
        sonda jq -e 'length==5 and .[0].centavos==2001 and .[4].centavos==2005'
}
implantar() {
    export LOTE="$1"
    lab up -d --no-deps --force-recreate api
    sonda curl -fsS --retry 30 --retry-delay 1 --retry-connrefused \
        --max-time 4 http://api:8080/pronto | grep -F Healthy
    sonda curl -fsS http://api:8080/busca/1 >/dev/null
    preco
}
medir() {
    local rc=0 saida
    saida=$(lab run --rm --no-deps -T carga) || rc=$?
    echo "$saida"
    test "$rc" = "$1"
    printf '%s\n' "$saida" | sed -n 's/^VITRINE //p' |
        sonda jq -es --argjson rc "$rc" '
          length==1 and (.[0] | .n==50 and .n2==5 and .corretas==1 and .perdidas==0 and
          .corretas1==1 and .corretas2==1 and .boas1==1 and
          (if $rc==99 then .p95>=250 and .boas==0.9 and .atrasos2==5 and .boas2==0
           else .p95<250 and .boas==1 and .atrasos2==0 and .boas2==1 end))'
}
lab build api sonda
lab up -d --wait db sonda
implantar false
medir 99
implantar true
medir 0
id=$(lab ps -q api)
lab stop api
test "$(docker inspect -f '{{.State.ExitCode}}' "$id")" = 0
echo "Ensaio concluído."
```

```bash
# Máquina
bash scripts/rede.sh
```

Procure as duas linhas `VITRINE`. A primeira deve mostrar 50 buscas, correção igual a 1 e p95 acima do limite. Na segunda, busque fração de boas igual a 1 e p95 abaixo de 250 ms. A mensagem de limite violado do primeiro cenário é intencional. O roteiro inteiro deve retornar zero e encerrar com “Ensaio concluído.” antes da limpeza.

Uma rodada da revisão teve 50 respostas corretas e p95 de 144,6 ms depois do recuo. Mesmo assim o ensaio parou. Como isso é possível? Só 49 respostas cumpriram o prazo. Divida 49 por 50 e encontrará 98%, abaixo dos 99% combinados. Guarde a linha `VITRINE` da falha, confira os tempos e repita sem outras cargas concorrentes na máquina. Se a diferença persistir, investigue o serviço. A medição sozinha não aponta a causa.

O [host genérico do .NET](https://learn.microsoft.com/en-us/dotnet/core/extensions/generic-host) recebe SIGTERM quando o Compose pede parada. Configuramos oito segundos para encerramento no host e doze no Compose. Esse intervalo deixa margem antes da interrupção forçada. O roteiro verifica a saída zero depois da carga. Não mede quanto trabalho em andamento conseguiria drenar sob saturação.

## Repita com um atalho

**Em `m`, substitua**

```bash
    watch) fixed "$@"; dev dotnet watch --project src/Api run --no-launch-profile -- --urls http://0.0.0.0:5590 ;;
    carga) fixed "$@"; docker compose run --rm --no-deps -T carga ;;
    help|-h|--help)
        cat <<'HELP'
```

**Por**

```bash
    watch) fixed "$@"; dev dotnet watch --project src/Api run --no-launch-profile -- --urls http://0.0.0.0:5590 ;;
    carga) fixed "$@"; docker compose run --rm --no-deps -T carga ;;
    wire) fixed "$@"; bash scripts/rede.sh ;;
    help|-h|--help)
        cat <<'HELP'
```

**Em `m`, substitua**

```bash
  watch               Acompanhar a API na porta interna 5590
  carga               Medir cinquenta buscas com k6
HELP
        ;;
```

**Por**

```bash
  watch               Acompanhar a API na porta interna 5590
  carga               Medir cinquenta buscas com k6
  wire                Ensaiar a versão Release em rede isolada
HELP
        ;;
```

```bash
# Máquina
./m wire
```

Use uma das formas ou repita para comparar a dispersão. Se a primeira partida demorar, distinga o tempo de obter imagens e compilar do intervalo da carga. Não altere a meta para acomodar uma máquina ocupada. Registre a interferência e faça outra execução com o mesmo perfil.

**Desafio.** Se a aplicação encerrar com 137, você aumentaria imediatamente a memória?

**Resposta comentada.** Investigue primeiro. O processo pode ter recebido um sinal de término forçado por atraso no encerramento ou por pressão de memória. Leia a linha `API estado=…` impressa antes da limpeza. Se o estado ainda for `running`, a saída ainda não é definitiva. Se a API já tiver parado, use `OOMKilled` para investigar pressão de memória. Uma falha anterior à criação do contêiner pode não ter essa linha. O código sozinho não identifica a causa.

**A seguir** · [12. Voltar sem perder a coluna](12%20-%20Voltar%20sem%20perder%20a%20coluna.md)
