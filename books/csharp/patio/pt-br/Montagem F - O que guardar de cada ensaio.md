# O que guardar de cada ensaio

Se duas pessoas medirem tempos diferentes, como descobrir se observaram o mesmo pedido? Defina o começo e o fim da medida antes de abrir o painel.

## Do sinal ao painel

Encontre a origem das medições e procure a mesma informação na consulta do painel. Um gráfico vazio pode significar que falta a coleta. Compare com um pedido cujo resultado você já conhece.

### Arquivo `infra/alerta.curl.example`

```example
url = "https://avisos.example.org/gancho"
proto = "=https"
```

### Arquivo `infra/patio-alerta.service`

```service
[Unit]
Description=Falha de backup do Pátio
[Service]
Type=oneshot
ExecStart=/usr/bin/curl --config /etc/patio/alerta.curl --max-time 15 --fail --silent --show-error --output /dev/null --data patio-backup-falhou
```

### Arquivo `obs/alertas.yml`

```yaml
groups:
  - name: patio
    rules:
      - alert: ColetaInterrompida
        expr: up == 0
        for: 2m
        annotations:
          summary: "Confira o processo e a conexão ao alvo {{ $labels.instance }}."
      - alert: ErrosRepetidos
        expr: increase(patio_erros_total[5m]) > 3
        for: 1m
        annotations:
          summary: "Compare prontidão e bloqueios de {{ $labels.app }}."
      - alert: PoucoDisco
        expr: node_filesystem_avail_bytes{mountpoint="/"} / node_filesystem_size_bytes{mountpoint="/"} < 0.15
        for: 5m
        annotations:
          summary: "Meça crescimento do banco, logs e imagens antes da limpeza."
      - alert: MemoriaBaixa
        expr: node_memory_MemAvailable_bytes / node_memory_MemTotal_bytes < 0.1
        for: 10m
        annotations:
          summary: "Compare containers, swap e registros de OOM."
```

### Arquivo `obs/compose.yaml`

```yaml
name: patio-obs
x-base: &base
  restart: unless-stopped
  logging:
    driver: local
    options: {max-file: "3", max-size: "10m"}
services:
  node:
    <<: *base
    image: prom/node-exporter:v1.9.1
    mem_limit: 128m
    pid: host
    volumes:
      - /:/host:ro,rslave
    command: ["--path.rootfs=/host"]
  prom:
    <<: *base
    image: prom/prometheus:v3.17.0
    mem_limit: 512m
    volumes:
      - ./prometheus.yml:/etc/prometheus/prometheus.yml:ro
      - ./alertas.yml:/etc/prometheus/alertas.yml:ro
      - series:/prometheus
    command:
      - --config.file=/etc/prometheus/prometheus.yml
      - --storage.tsdb.path=/prometheus
      - --storage.tsdb.retention.time=7d
      - --storage.tsdb.retention.size=2GB
    ports: ["127.0.0.1:9090:9090"]
    networks: [default, a, b]
  grafana:
    <<: *base
    image: grafana/grafana:13.4.0
    mem_limit: 384m
    ports: ["127.0.0.1:3300:3000"]
    environment:
      PROM_URL: http://prom:9090
      GF_SECURITY_ADMIN_PASSWORD__FILE: /run/secrets/grafana
      GF_USERS_ALLOW_SIGN_UP: "false"
      GF_AUTH_ANONYMOUS_ENABLED: "false"
    volumes:
      - ./provisioning:/etc/grafana/provisioning:ro
      - ./paineis:/var/lib/paineis:ro
      - painel:/var/lib/grafana
    secrets: [grafana]
networks:
  a: {external: true, name: patio-web-tarefas}
  b: {external: true, name: patio-web-catalogo}
volumes:
  series:
  painel:
secrets:
  grafana: {file: ../.segredos/grafana}
```

### Arquivo `obs/paineis/patio.json`

```json
{
  "uid": "patio-vps",
  "title": "Pátio · Plantão",
  "schemaVersion": 39,
  "version": 1,
  "refresh": "30s",
  "time": {
    "from": "now-30m",
    "to": "now"
  },
  "panels": [
    {
      "title": "p95 aproximado por aplicação",
      "type": "timeseries",
      "id": 1,
      "gridPos": {
        "x": 0,
        "y": 0,
        "w": 12,
        "h": 8
      },
      "datasource": {
        "uid": "patio-prom",
        "type": "prometheus"
      },
      "targets": [
        {
          "refId": "A",
          "expr": "histogram_quantile(0.95, sum by(le,app) (rate(patio_http_seconds_bucket[5m])))"
        }
      ],
      "fieldConfig": {
        "defaults": {
          "unit": "s"
        },
        "overrides": []
      }
    },
    {
      "title": "Respostas 5xx por segundo",
      "type": "timeseries",
      "id": 2,
      "gridPos": {
        "x": 12,
        "y": 0,
        "w": 12,
        "h": 8
      },
      "datasource": {
        "uid": "patio-prom",
        "type": "prometheus"
      },
      "targets": [
        {
          "refId": "A",
          "expr": "sum by(app) (rate(patio_erros_total[5m]))"
        }
      ],
      "fieldConfig": {
        "defaults": {
          "unit": "reqps"
        },
        "overrides": []
      }
    },
    {
      "title": "Reinícios observados",
      "type": "timeseries",
      "id": 3,
      "gridPos": {
        "x": 0,
        "y": 8,
        "w": 12,
        "h": 8
      },
      "datasource": {
        "uid": "patio-prom",
        "type": "prometheus"
      },
      "targets": [
        {
          "refId": "A",
          "expr": "changes(patio_inicio_seconds[30m])"
        }
      ],
      "fieldConfig": {
        "defaults": {
          "unit": "short"
        },
        "overrides": []
      }
    },
    {
      "title": "Sessões da aplicação",
      "type": "timeseries",
      "id": 4,
      "gridPos": {
        "x": 12,
        "y": 8,
        "w": 12,
        "h": 8
      },
      "datasource": {
        "uid": "patio-prom",
        "type": "prometheus"
      },
      "targets": [
        {
          "refId": "A",
          "expr": "patio_conexoes"
        }
      ],
      "fieldConfig": {
        "defaults": {
          "unit": "short"
        },
        "overrides": []
      }
    },
    {
      "title": "CPU ocupada",
      "type": "timeseries",
      "id": 5,
      "gridPos": {
        "x": 0,
        "y": 16,
        "w": 12,
        "h": 8
      },
      "datasource": {
        "uid": "patio-prom",
        "type": "prometheus"
      },
      "targets": [
        {
          "refId": "A",
          "expr": "100 * (1 - avg(rate(node_cpu_seconds_total{mode=\"idle\"}[5m])))"
        }
      ],
      "fieldConfig": {
        "defaults": {
          "unit": "percent"
        },
        "overrides": []
      }
    },
    {
      "title": "Memória usada sem a disponível",
      "type": "timeseries",
      "id": 6,
      "gridPos": {
        "x": 12,
        "y": 16,
        "w": 12,
        "h": 8
      },
      "datasource": {
        "uid": "patio-prom",
        "type": "prometheus"
      },
      "targets": [
        {
          "refId": "A",
          "expr": "node_memory_MemTotal_bytes - node_memory_MemAvailable_bytes"
        }
      ],
      "fieldConfig": {
        "defaults": {
          "unit": "bytes"
        },
        "overrides": []
      }
    },
    {
      "title": "Disco disponível na raiz",
      "type": "timeseries",
      "id": 7,
      "gridPos": {
        "x": 0,
        "y": 24,
        "w": 12,
        "h": 8
      },
      "datasource": {
        "uid": "patio-prom",
        "type": "prometheus"
      },
      "targets": [
        {
          "refId": "A",
          "expr": "node_filesystem_avail_bytes{mountpoint=\"/\"}"
        }
      ],
      "fieldConfig": {
        "defaults": {
          "unit": "bytes"
        },
        "overrides": []
      }
    },
    {
      "title": "Alvos de coleta",
      "type": "timeseries",
      "id": 8,
      "gridPos": {
        "x": 12,
        "y": 24,
        "w": 12,
        "h": 8
      },
      "datasource": {
        "uid": "patio-prom",
        "type": "prometheus"
      },
      "targets": [
        {
          "refId": "A",
          "expr": "up"
        }
      ],
      "fieldConfig": {
        "defaults": {
          "unit": "short"
        },
        "overrides": []
      }
    }
  ]
}
```

### Arquivo `obs/prometheus.yml`

```yaml
global:
  scrape_interval: 15s
  evaluation_interval: 15s
rule_files: [/etc/prometheus/alertas.yml]
scrape_configs:
  - job_name: patio
    metrics_path: /metricas
    static_configs:
      - targets: ['api-tarefas:8080']
        labels: {app: tarefas}
      - targets: ['api-catalogo:8080']
        labels: {app: catalogo}
  - job_name: sistema
    static_configs:
      - targets: ['node:9100']
```

### Arquivo `obs/provisioning/dashboards/patio.yaml`

```yaml
apiVersion: 1
providers:
  - name: Patio
    type: file
    options:
      path: /var/lib/paineis
```

### Arquivo `obs/provisioning/datasources/patio.yaml`

```yaml
apiVersion: 1
datasources:
  - name: Patio
    uid: patio-prom
    type: prometheus
    access: proxy
    url: $PROM_URL
    isDefault: true
    editable: false
```

## Um registro sem credenciais

Faça anotações em outra cópia, fora do projeto. Registre o que observou e o que ainda precisaria medir em uma máquina separada.

### Arquivo `infra/inventario.md`

```text
# Ficha de operação sem segredos

| Campo | Planejado | Observado | Quando e por quem |
| --- | --- | --- | --- |
| Região, sistema, recursos, disco livre | | | |
| IPv4, IPv6 e rota de administração | | | |
| Nome DNS, TTL e validade TLS | | | |
| Pessoa com acesso de resgate e teste | | | |
| Impressão digital pública do host | | | |
| Repositório e revisões dos dois apps | | | |
| Cópia externa mais recente e teste de recuperação | | | |
| Data e preço de renovação, armazenamento e tráfego | | | |

## Antes de liberar a oficina

Preencha uma linha por controle e por família de rede em uso. Use identificadores e horários, sem senhas, chaves privadas, tokens, códigos de recuperação ou URLs de alerta.

| Decisão | Prova esperada | Resultado, hora UTC e responsável | Ação se faltar |
| --- | --- | --- | --- |
| Acesso | Console independente ou resgate testado, segunda sessão por chave e sudo | | Manter sessão existente e adiar restrição |
| Firewall | Origem administrativa alcança SSH, demais origens só os serviços públicos previstos | | Rever origem e camada alterada |
| Nomes e TLS | A e, se usado, AAAA corretos, nome verificado e prazo observado | | Manter acesso restrito |
| Tarefas e Catálogo | 401 na raiz e lista sem conta, prontidão correta, gravação autorizada relida | | Suspender entrega |
| Perda do servidor | Cópia externa legível, tempo para recuperar e último registro que voltou | | Corrigir e repetir em destino novo |
| Continuidade | Alerta recebido fora da VPS, pessoa de plantão e próxima janela de correções | | Definir quem responde, inclusive sem o painel |

## Registro de experiência

| Hipótese | Mudança | Medida inicial | Resultado | Interpretação | Limite | Como desfazer |
| --- | --- | --- | --- | --- | --- | --- |
| | | | | | | |

## Relato

Data UTC, primeiro sintoma, usuários afetados, último estado bom, sinais por camada, hipótese descartada, mudança, efeito observado, contagem e integridade, tempo de retorno, risco restante, ação preventiva, responsável e data de revisão.
```

## O comando que reúne os roteiros

Guarde `m` na raiz. Ele delega a ação. A primeira aula mostra como desenvolver seu próprio atalho. Mantenha o arquivo original para comparar argumentos e diretórios.

### Executável `m`

```bash
#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
acao=${1:-help}
if (( $# ));then shift;fi
dev() {
  local pasta=$1 imagem=$2
  shift 2
  local -a tty=()
  if [[ -t 0 && -t 1 ]];then tty=(-it);fi
  exec docker run --rm "${tty[@]}" --user "$(id -u):$(id -g)" -e HOME=/tmp \
    -e NUGET_PACKAGES=/work/.pacotes -e DOTNET_USE_POLLING_FILE_WATCHER=1 \
    -v "$PWD/$pasta:/work" -w /work "$imagem" "$@"
}
case "$acao" in
  help) echo 'versoes | lab construir|iniciar|testar|publicar v1|v2|copiar|restaurar|parar-novo|medir|sql|quebrar|recuperar|parar'
        echo 'fronteira | portas | bloqueio | observar | base | app tarefas|catalogo | migrar | dotnet | npm | shell' ;;
  versoes) docker version && docker compose version ;;
  lab) exec bash laboratorio/lab "$@" ;;
  fronteira|portas|bloqueio|observar) exec bash "laboratorio/$acao" "$@" ;;
  base) exec docker compose "$@" ;;
  app|migrar) exec bash "scripts/$acao" "$@" ;;
  dotnet) dev api mcr.microsoft.com/dotnet/sdk:10.0.405 dotnet "$@" ;;
  npm) dev web node:26.14.0-alpine npm "$@" ;;
  shell) dev api mcr.microsoft.com/dotnet/sdk:10.0.405 bash "$@" ;;
  *) exit 2 ;;
esac
```

## Quem pode executar o quê

Salvar texto não dá permissão de execução. Marque só os arquivos indicados como executáveis. O prefixo `./` escolhe o programa desta pasta. Antes de rodar, leia o que ele encaminha ao Docker.

```bash
chmod +x laboratorio/bloqueio laboratorio/fronteira laboratorio/lab laboratorio/navegador
chmod +x laboratorio/observar laboratorio/portas m scripts/app
chmod +x scripts/conferir scripts/copia scripts/entregar scripts/etapa
chmod +x scripts/migrar scripts/permissoes scripts/preparar scripts/receber
chmod +x scripts/restaurar scripts/roteiro scripts/testar-entrega scripts/voltar
```

## Uma prova pequena

Peça a versão ao SDK, sem subir o laboratório. Confira se obteve `10.0.405` nos dois caminhos. O segundo usa o mesmo diretório da API. O construtor da tela depende de outro ambiente.

```bash
docker run --rm --user "$(id -u):$(id -g)" -e HOME=/tmp \
  -v "$PWD/api:/work" -w /work mcr.microsoft.com/dotnet/sdk:10.0.405 dotnet --version
./m dotnet --version
```

Se o terminal recusar `./m`, confira a permissão de execução e se a primeira linha foi salva com LF. A versão do SDK prova que o atalho encaminhou o pedido. A prova da aplicação virá com a gravação de dados e a recuperação.

[Sumário](Sum%C3%A1rio.md) · [Voltar à primeira aula](01%20-%20O%20que%20cabe%20na%20primeira%20m%C3%A1quina.md) · [Continuar em G · O mapa e a folha de plantão](Montagem%20G%20-%20O%20mapa%20e%20a%20folha%20de%20plant%C3%A3o.md)
