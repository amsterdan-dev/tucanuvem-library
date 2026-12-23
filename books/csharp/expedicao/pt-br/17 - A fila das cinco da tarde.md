# 17. A fila das cinco da tarde

Quatro operadores repetem a emissão enquanto o caminhão espera. Um painel mostra respostas em dois milissegundos. Outro mostra reclamações de números trocados. Que informação falta no primeiro painel?

O laboratório combina tempo, falhas HTTP e o que cada pessoa efetivamente recebeu. Vamos envolver a imagem Release numa rede nova. Toda a carga fica no serviço local do Compose. Não aceite uma URL externa como parâmetro deste ensaio.

## Primeiro escolha a pergunta

| Pergunta | Experimento |
| --- | --- |
| Quanto custa chamar `Postage.Cents` isoladamente? | Microbenchmark com aquecimento e várias medições |
| A repetição funciona com quatro operadores? | Carga com perfil fixo e verificação do efeito |
| Quando começa a degradação? | Estresse em degraus, com critérios para interromper |
| Como a API reage à chegada súbita de trabalho? | Pico seguido de observação da recuperação |
| Há crescimento contínuo de memória ou conexões? | Duração prolongada com séries temporais |

Escolhemos a segunda pergunta. A cada usuário virtual atribuímos uma chave. Em cada volta ele registra e repete o pedido. Preservar a chave entre voltas concentra o ensaio no caminho de repetição. Se a pergunta fosse sobre o crescimento da tabela, precisaríamos de chaves novas e da versão com banco.

**Arquivo `scripts/load.js`**

```js
import http from 'k6/http'
import { check, sleep } from 'k6'

export const options = {
  vus: 4,
  duration: '8s',
  thresholds: {
    http_req_duration: ['p(95)<500'],
    http_req_failed: ['rate<0.01'],
    checks: ['rate==1'],
    iterations: ['count>=40']
  }
}

let original

export default function () {
  const shipment = '11111111-1111-4111-8111-' + String(__VU).padStart(12, '0')
  const body = JSON.stringify({ shipment, grams: 501 })
  const send = () => http.post('http://api:8080/etiquetas', body, {
    headers: { 'Content-Type': 'application/json' }, timeout: '2s'
  })
  const first = send()
  const again = send()
  check([first, again], {
    'duas respostas válidas para a mesma etiqueta': pair => {
      if (pair.some(r => r.status !== 200)) return false
      try {
        const [a, b] = pair.map(r => r.json())
        if (![a, b].every(item => item.shipment === shipment && item.grams === 501
          && Number.isInteger(item.number) && item.number > 0)) return false
        if (original === undefined) original = a.number
        return a.number === original && b.number === original
      } catch {
        return false
      }
    }
  })
  sleep(0.1)
}
```

Um operador recebe `[7, 7]` na primeira volta e `[8, 8]` na segunda. Se cada volta comparar só os seus dois números, ambas serão aprovadas. Mas a remessa do operador continuou a mesma.

Declaramos `original` fora da função que se repete. Pelo [ciclo de execução do k6](https://grafana.com/docs/k6/latest/using-k6/test-lifecycle/), cada usuário virtual tem sua própria cópia. Cada operador guarda o primeiro número válido e exige o mesmo nas voltas seguintes. Declarar a variável dentro da função faria o operador esquecer a etiqueta anterior.

A variável `original` pertence a um usuário virtual. Ela permite conferir a repetição da etiqueta daquele usuário. Se todas as caixas recebessem sempre o número 1, com o peso e a remessa certos, essa condição sozinha poderia passar. Para comparar números de caixas distintas, volte à prova de concorrência do capítulo 10.

O `check` avalia um **par** de respostas e inclui a identidade da caixa. Uma resposta válida para a caixa errada também reprova. O bloco `thresholds` torna as [condições do k6](https://grafana.com/docs/k6/latest/using-k6/thresholds/) critérios de saída do processo. Uma simples contagem de verificações falhas no relatório poderia passar despercebida numa rotina automática.

- O percentil 95 das requisições deve ficar abaixo de 500 ms. As mais lentas ainda merecem investigação.
- A fração de falhas HTTP deve ficar abaixo de 1%. Exigimos sucesso funcional em todos os pares.
- Queremos ao menos quarenta voltas. Uma única resposta feliz seria uma amostra pobre demais até para este ensaio.

Esses números são escolhas didáticas. Em um serviço real, derive os critérios da espera tolerável para quem está trabalhando e da distribuição de tráfego observada. É um modelo fechado. Quando a API fica lenta, o mesmo operador começa a próxima volta mais tarde e a taxa oferecida cai.

## Aqueça a rota antes de medir

**Arquivo `compose.load.yaml`**

```yaml
services:
  load:
    image: grafana/k6:2.4.0
    command: ["run", "--no-usage-report", "/load.js"]
    volumes:
      - ./scripts/load.js:/load.js:ro
```

O primeiro cliente confirma a prontidão e percorre a história de uma caixa. Depois o k6 inicia sua própria contagem. O arquivo entra no container para leitura e desativamos o envio do relatório de uso.

```bash
# Máquina
(
  set -eu
  trial_id=$(docker run --rm --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid)
  project="exp-carga-${trial_id:?}"
  echo "Ensaio $project" >&2
  dc() { docker compose -p "$project" -f compose.prova.yaml -f compose.load.yaml "$@"; }
  trap 'dc down --volumes --rmi local' EXIT
  dc up -d --build api
  dc run --rm --build -T client
  dc run --rm -T load
)
```

**Arquivo `scripts/load.sh`**

```bash
#!/usr/bin/env bash
set -euo pipefail
trial_id=$(docker run --rm --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid)
project="exp-load-${trial_id:?}"
echo "Ensaio $project" >&2
dc() { docker compose -p "$project" -f compose.prova.yaml -f compose.load.yaml "$@"; }
trap 'dc down --volumes --rmi local' EXIT
dc up -d --build api
dc run --rm --build -T client
dc run --rm -T load
```

O atalho `load` coordena os serviços na máquina. A opção `-T` permite ler a saída sem um terminal interativo, inclusive em uma tarefa automatizada. Cada partida aquece a rota novamente.

**Em `m`, substitua**

```bash
    metrics) fixed "$@"; dev bash scripts/metrics.sh ;;
    help|-h|--help)
```

**Por**

```bash
    metrics) fixed "$@"; dev bash scripts/metrics.sh ;;
    load) fixed "$@"; bash scripts/load.sh ;;
    help|-h|--help)
```

**Em `m`, substitua**

```bash
  metrics             Comparar cobertura e mutação em cópias
HELP
```

**Por**

```bash
  metrics             Comparar cobertura e mutação em cópias
  load                Medir repetições em rede isolada
HELP
```

```bash
# Máquina
./m load
```

Na primeira prova desta edição houve 312 pares, 624 pedidos e zero falhas HTTP. O p95 observado foi 2,06 ms. Compare as contagens entre si antes de comparar tempos. O cliente divide a máquina com a API e o armazenamento é em memória. Esses valores não estimam capacidade em produção.

## Exercício · Faça o servidor errar depressa

Em uma cópia do ensaio, troque apenas o peso **esperado** na comparação para 502. Conserve o pedido com 501. Execute a carga local e verifique o código de saída com `echo $?` imediatamente depois.

**Resposta comentada.** O transporte pode continuar sem falhas. A verificação funcional deve cair a zero e o processo terminar com código diferente de zero. O resumo conta pares reprovados. Como distinguir o primeiro pedido da repetição? Guarde o relatório. Nessa cópia, logo depois de ler o JSON do par, acrescente `if (__ITER === 0) console.log(__VU, a.grams, b.grams)`. Repita a prova. Na primeira rodada de cada operador você deve ver dois pesos de 501 g. O defeito está na expectativa de 502 g. Retire a linha de diagnóstico, restaure 501 e confira que a prova volta a passar.

**A seguir** · [A última etiqueta antes da entrega](18%20-%20A%20%C3%BAltima%20etiqueta%20antes%20da%20entrega.md)
