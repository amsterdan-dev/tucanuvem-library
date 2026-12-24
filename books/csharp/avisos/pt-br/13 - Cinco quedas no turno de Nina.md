# 13. Cinco quedas no turno de Nina

Volte à pergunta das nove. A central caiu depois que o fornecedor aceitou o aviso. Para defender uma decisão de reenvio, Nina quer ver o histórico do outro lado da rede. Vamos produzir esse histórico com os executáveis em Release, sem tocar nos dados da bancada.

## Junte saída e entrada

Nina cadastrou dois avisos, um para a consulta das oito e outro para a das nove. Confirme o primeiro e olhe a próxima pendência. A consulta das nove ainda precisa estar lá. Se só tivéssemos um aviso, uma atualização que marcasse todas as linhas como publicadas pareceria correta.

Agora interrompa a saída depois de publicar o segundo aviso e antes de marcá-lo como publicado. Na volta, ele é enviado à fila de novo. Antes de olhar o teste, preencha duas colunas no papel. Quantas entregas o consumidor vai ler para cada consulta? Quantos efeitos o fornecedor vai registrar?

Esperamos uma entrega para a primeira, duas para a segunda e um efeito para cada pessoa. Na fila de teste usamos um único publicador e um consumidor. Depois de ler a primeira mensagem, confira que só a reserva dela existe. A leitura seguinte cria a outra reserva. Na última leitura a segunda já está concluída.

**Arquivo `tests/Checks/RoteiroTests.cs`**

```csharp
using Fluxo;
using Xunit;

public class RoteiroTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DuasPublicacoesUmEnvio(bool chave)
    {
        var ct = TestContext.Current.CancellationToken;
        using var lab = new Laboratorio();
        using var parceiro = new Parceiro();
        await using var mq = await Corretor.Criar(ct);
        var primeiro = lab.Novo(chave) with { Texto = "Consulta às oito" };
        var a = lab.Novo(chave);
        lab.Banco.Registrar(primeiro);
        lab.Banco.Registrar(a);
        var saida = new Publicador(lab.Banco, mq.Fila);
        Assert.Equal(primeiro.Id, lab.Banco.Proximo()!.Id);
        Assert.True(await saida.Passo(ct));
        Assert.Equal(a.Id, lab.Banco.Proximo()!.Id);
        await Assert.ThrowsAsync<Interrupcao>(() => saida.Passo(ct, marco =>
        {
            if (marco == "depois") throw new Interrupcao();
        }));
        Assert.True(await saida.Passo(ct));
        Assert.Null(lab.Banco.Proximo());
        var entrada = new Consumidor(lab.Banco, mq.Fila, parceiro.Transporte);
        Assert.Equal("enviado", await entrada.Passo(ct));
        Assert.Equal(new Registro(primeiro, "concluido"), lab.Banco.Consultar(primeiro.Id));
        Assert.Null(lab.Banco.Consultar(a.Id));
        Assert.Equal("enviado", await entrada.Passo(ct));
        var reinicio = new Banco(lab.Caminho);
        Assert.Equal(new Registro(a, "concluido"), reinicio.Consultar(a.Id));
        var volta = new Consumidor(reinicio, mq.Fila, parceiro.Transporte);
        Assert.Equal("concluido", await volta.Passo(ct));
        Assert.Equal("vazio", await volta.Passo(ct));
        var anterior = await parceiro.Conferir(primeiro.Id, ct);
        Assert.Equal(1, anterior.Tentativas);
        Assert.Equal(1, anterior.Efeitos);
        var h = await parceiro.Conferir(a.Id, ct);
        Assert.Equal(1, h.Tentativas);
        Assert.Equal(1, h.Efeitos);
    }
}
```

```bash
# Máquina
./m only RoteiroTests
./m test
```

Espere 67 testes. Se alguém resolver reenviar toda reserva repetida, a leitura da cópia das nove deixará de retornar `concluido`. A consulta ao provedor também expõe a diferença entre uma tentativa extra e um efeito extra.

## Tire o SDK da execução

Limite o contexto da imagem aos fontes necessários. Arquivos locais de ambiente, banco e saídas anteriores ficam de fora. A primeira etapa compila. As imagens finais recebem o runtime e os artefatos publicados. O cliente de ensaio inclui duas ferramentas de verificação e um diretório gravável pelo usuário de aplicação.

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
RUN dotnet publish src/Provedor -c Release -o /out/api \
    && dotnet publish src/Central -c Release -o /out/central

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16 AS base
WORKDIR /app
RUN mkdir /dados && chown "$APP_UID" /dados
ENV ArquivoAvisos=/dados/ensaio.db

FROM base AS client
RUN apt-get update && apt-get install -y --no-install-recommends curl jq \
    && rm -rf /var/lib/apt/lists/*
COPY --from=build /out/central .
COPY scripts/rede.sh .
USER $APP_UID
ENTRYPOINT ["bash", "rede.sh"]

FROM base AS api
COPY --from=build /out/api .
USER $APP_UID
ENTRYPOINT ["dotnet", "Provedor.dll"]
```

O cliente inicia processos independentes sobre o mesmo arquivo dentro do contêiner. O provedor fica em outro contêiner, preservando a memória enquanto derrubamos a central. Use `provedor` e `broker` como nomes da rede interna. Nenhuma porta do ensaio precisa ser publicada.

**Arquivo `compose.rede.yaml`**

```yaml
services:
  provedor:
    build:
      context: .
      target: api
    environment:
      ASPNETCORE_HTTP_PORTS: "8080"
  client:
    build:
      context: .
      target: client
    environment:
      Provedor: http://provedor:8080/
      FILA_CHAVE: ${FILA_CHAVE:?gere a chave}
    depends_on:
      broker:
        condition: service_healthy
      provedor:
        condition: service_started
  broker:
    image: rabbitmq:4.4.2-alpine
    hostname: broker
    environment:
      RABBITMQ_DEFAULT_USER: aluno
      RABBITMQ_DEFAULT_PASS: ${FILA_CHAVE:?gere a chave}
    healthcheck:
      test: ["CMD", "rabbitmq-diagnostics", "-q", "check_port_connectivity"]
      interval: 5s
      timeout: 8s
      retries: 20
networks:
  default:
    internal: true
```

## Leia o roteiro antes de executá-lo

O script exige 92 em cada interrupção. Qualquer outro código deve falhar a prova. A função `conferir` compara os dois campos no provedor. A última experiência envia SIGTERM ao serviço contínuo e espera o processo terminar. O limite de consultas impede aguardar para sempre por um recibo ausente.

**Arquivo `scripts/rede.sh`**

```bash
#!/usr/bin/env bash
set -euo pipefail
base=http://provedor:8080
curl -fsS --retry 20 --retry-connrefused --retry-delay 1 --max-time 5 "$base/pronto" |
    jq -e '.=="avisos"'
central() { dotnet Central.dll "$@"; }
cortar() {
    local rc=0
    central "$@" || rc=$?
    test "$rc" = 92
}
reentrega() {
    local resultado
    for tentativa in {1..12}; do
        resultado=$(central consumir)
        if [[ $resultado != vazio ]]; then
            printf '%s\n' "$resultado"
            return 0
        fi
        sleep 1
    done
    echo "A mensagem não voltou em doze consultas." >&2
    return 1
}
conferir() {
    curl -fsS --max-time 5 "$base/historico/$1" |
        jq -er --arg id "$1" --argjson t "$2" --argjson e "$3" '
          "\($id) tentativas=\(.tentativas) efeitos=\(.efeitos)" as $visto |
          if .tentativas == $t and .efeitos == $e then $visto
          else error("\($visto) esperado tentativas=\($t) efeitos=\($e)") end'
}
novo() {
    id=$(cat /proc/sys/kernel/random/uuid)
    central novo "$id" "$1" "Exame pronto" | grep -Fx registrado
}

novo com
cortar publicar antes
central pendente | grep -Fx "$id"
cortar publicar depois
central pendente | grep -Fx "$id"
central publicar | grep -Fx publicado
central pendente | grep -Fx vazio
central consumir | grep -Fx enviado
central consumir | grep -Fx concluido
conferir "$id" 1 1

novo com
central publicar
cortar consumir aceito
reentrega | grep -Fx enviado
central estado "$id" | grep -Fx concluido
conferir "$id" 2 1

novo sem
central publicar
cortar consumir aceito
reentrega | grep -Fx incerto
central estado "$id" | grep -Fx incerto
central conciliar "$id" | grep -Fx concluido
central estado "$id" | grep -Fx concluido
conferir "$id" 1 1

novo com
central publicar
cortar consumir gravado
reentrega | grep -Fx concluido
central consumir | grep -Fx vazio
conferir "$id" 1 1

id=$(cat /proc/sys/kernel/random/uuid)
for vez in 1 2; do
    curl -fsS --max-time 5 -H 'Content-Type: application/json' -d '{"texto":"Oi"}' \
        "$base/envios/$id" >/dev/null
done
conferir "$id" 2 2

novo com
dotnet Central.dll turno >/tmp/turno.log 2>&1 &
pid=$!
for tentativa in {1..30}; do
    if curl -fs --max-time 2 "$base/historico/$id" >/dev/null &&
        central estado "$id" | grep -Fxq concluido; then break; fi
    sleep 1
done
central estado "$id" | grep -Fx concluido
kill -TERM "$pid"
wait "$pid"
conferir "$id" 1 1
echo "Cinco quedas, seis históricos conferidos."
```

Sorteie um nome exclusivo para que a limpeza não alcance uma execução anterior. O bloco cria uma chave para o ensaio e registra uma limpeza restrita a esse projeto. `--exit-code-from client` faz o resultado do cliente chegar ao terminal. `--abort-on-container-exit` manda encerrar os serviços restantes quando um deles termina.

```bash
# Máquina
(
  set -eu
  FILA_CHAVE=$(docker run --rm --network none mcr.microsoft.com/dotnet/sdk:10.0.405 cat /proc/sys/kernel/random/uuid)
  export FILA_CHAVE
  id=$(docker run --rm --network none --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid)
  project="avisos-rede-${id:?}"
  echo "Ensaio $project"
  trap 'docker compose -p "$project" -f compose.rede.yaml down --volumes --rmi local' EXIT
  docker compose -p "$project" -f compose.rede.yaml up --build --abort-on-container-exit --exit-code-from client
)
```

Confronte cada linha `tentativas=… efeitos=…` com a tabela. A linha mostra os valores recebidos do provedor. Se houver divergência, o roteiro informa o ID, os valores observados e os esperados antes de sair. O roteiro exige a contagem exata na rede isolada. A função `reentrega` espera por uma mensagem ainda em trânsito, com até doze consultas. Só repete se a fila respondeu `vazio`. Um erro da central interrompe o ensaio. Uma tentativa HTTP extra também faz a conferência falhar, mesmo quando houve um único efeito. Nesse caso, confira os tempos no provedor e refaça a prova numa bancada livre antes de atribuir a diferença ao consumidor, como na aula 9.

O quinto cenário é o controle. Enviamos de propósito duas chamadas sem chave, fora da proteção da central.

| Caso | Interrupção ou ação | Tentativas | Efeitos |
| --- | --- | ---: | ---: |
| 1 | Antes de publicar e depois de confirmar a publicação | 1 | 1 |
| 2 | Depois do aceite com chave | 2 | 1 |
| 3 | Depois do aceite sem chave, seguido de conciliação | 1 | 1 |
| 4 | Depois da conclusão local, antes do ACK | 1 | 1 |
| 5 | Dois POSTs diretos sem chave | 2 | 2 |
| 6 | Turno contínuo encerrado após a conclusão | 1 | 1 |

Se aparecer 92 fora da função de corte, confira os argumentos do comando. Se a conexão HTTP falhar, verifique o nome do serviço e a porta 8080 interna. `localhost` no cliente aponta para o próprio cliente.

## Guarde a prova para o próximo incidente

O atalho também sorteia um identificador para formar o nome da bancada e mostra esse nome no terminal. Rode-o como alternativa ao bloco completo ou para repetir a experiência com estado novo. A limpeza descarta os volumes do ensaio. O `down` da bancada, sem `--volumes`, conserva a base e a fila de estudo.

**Em `m`, substitua**

```bash
    provedor) fixed "$@"; dev dotnet watch --project src/Provedor run --no-launch-profile -- --urls http://0.0.0.0:5580 ;;
    turno) fixed "$@"; dev dotnet run --project src/Central -- turno ;;
    help|-h|--help)
        cat <<'HELP'
```

**Por**

```bash
    provedor) fixed "$@"; dev dotnet watch --project src/Provedor run --no-launch-profile -- --urls http://0.0.0.0:5580 ;;
    turno) fixed "$@"; dev dotnet run --project src/Central -- turno ;;
    wire) fixed "$@"
        FILA_CHAVE=$(docker run --rm --network none mcr.microsoft.com/dotnet/sdk:10.0.405 cat /proc/sys/kernel/random/uuid)
        export FILA_CHAVE
        id=$(docker run --rm --network none --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid)
        project="avisos-rede-${id:?}"
        echo "Ensaio $project" >&2
        lab() { docker compose -p "$project" -f compose.rede.yaml "$@"; }
        trap 'lab down --volumes --rmi local' EXIT
        lab up --build --abort-on-container-exit --exit-code-from client ;;
    help|-h|--help)
        cat <<'HELP'
```

**Em `m`, substitua**

```bash
  provedor              Acompanhar o servidor HTTP na porta interna 5580
  turno                 Processar até receber o sinal de parada
HELP
        ;;
```

**Por**

```bash
  provedor              Acompanhar o servidor HTTP na porta interna 5580
  turno                 Processar até receber o sinal de parada
  wire                  Ensaiar quedas numa rede descartável
HELP
        ;;
```

```bash
# Máquina
./m wire
./m down
```

Espere “Cinco quedas, seis históricos conferidos.” e código zero no ensaio. As quatro primeiras linhas da tabela cobrem cinco interrupções. A primeira contém duas.

No teste `DuasPublicacoesUmEnvio`, confira em que momento trocamos de consumidor. O primeiro já gravou `concluido`. O próximo abre o mesmo arquivo e reconhece o pedido. A contagem de tentativas do parceiro continua em um. Se a primeira queda tivesse ocorrido antes dessa gravação, qual seria o risco? Volte às duas linhas `aceito` do capítulo 9 antes de responder.

**Decisão final.** O fornecedor guarda chaves por 24 horas. Um aviso com estado `enviando` reaparece depois de 26 horas. Escreva quatro linhas com o risco, sua decisão, a evidência que procuraria e o que o faria mudar de ideia.

**Resposta comentada.** A chave pode ter expirado. Eu suspenderia o envio automático e consultaria o recibo pelo ID. Uma confirmação compatível permite encerrar o caso. Uma garantia documentada de retenção mais longa, válida para essa operação, poderia autorizar a repetição. Nosso protótipo não mede a idade da chave. Antes de operar sob esse contrato, persistiria a hora da primeira tentativa e bloquearia repetições fora do prazo.

O que Nina pode afirmar depende de quem conserva a prova. O SQLite guarda intenção e conclusão, o RabbitMQ acompanha entregas e o fornecedor conhece o efeito externo. O laboratório demonstra como retomar em pontos escolhidos. A [confiabilidade ponta a ponta](https://www.rabbitmq.com/docs/reliability) ainda depende da retenção, da disponibilidade e do contrato de cada participante.

[Voltar ao sumário](Sum%C3%A1rio.md)
