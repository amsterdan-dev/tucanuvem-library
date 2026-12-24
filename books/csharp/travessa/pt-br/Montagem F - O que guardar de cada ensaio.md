# O que guardar de cada ensaio

Se duas pessoas medirem tempos diferentes, como descobrir se observaram o mesmo pedido? Defina o começo e o fim da medida antes de abrir o painel.

## Do sinal ao painel

Encontre a origem das medições e procure a mesma informação na consulta do painel. Um gráfico vazio pode significar que falta a coleta. Compare com um pedido cujo resultado você já conhece.

### Arquivo `obs/paineis/travessa.json`

```json
{
  "uid": "travessa",
  "title": "Travessa · duas bancadas",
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
      "title": "Sessões PostgreSQL por nó da API",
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
  scrape_interval: 3s
scrape_configs:
  - job_name: travessa
    metrics_path: /metricas
    static_configs:
      - targets: ['127.0.0.1:8081']
        labels: {app: app01}
      - targets: ['127.0.0.1:8082']
        labels: {app: app02}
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

### Arquivo `vm/inventario.md`

```text
# Travessa · inventário dos convidados

Este arquivo pertence ao percurso Linux com KVM e libvirt. No host pessoal nunca inicie o Compose desta pasta. Ele compartilha a rede de **cada convidado**. A bancada de contêineres usa o Compose da raiz e não precisa desta sub-rede.

Faixa ilustrativa `10.77.40.0/24`, rede libvirt `travessa-lab` sem encaminhamento externo. Confira a ausência de sobreposição no host, Docker, LAN e VPN. Em caso de colisão é mais seguro permanecer na bancada até revisar em conjunto XML, Netplan, firewall, inventário, pacotes, Compose, autenticação do PostgreSQL, k6 e VRRP. Confirme em qual convidado está pelo console antes de administrar. A interface de exemplo é `enp1s0`. Não presuma que tem esse nome.

| Domínio libvirt | Nome no Ubuntu | IP | vCPU e RAM de partida | Função e portas de entrada |
| --- | --- | --- | --- | --- |
| — | Host Linux | 10.77.40.1 | Reservar memória para host e QEMU | Cliente SSH e HTTPS |
| travessa-lb01 | lb01 | 10.77.40.10 | 1 e 1 GiB | HAProxy 8443 TCP de .1 e administração 9999 somente em loopback |
| travessa-app01 | app01 | 10.77.40.21 | 2 e 1,5 GiB | Node 3000 e API 8080 TCP da entrada |
| travessa-app02 | app02 | 10.77.40.22 | 2 e 1,5 GiB | Node 3000 e API 8080 TCP da entrada |
| travessa-db01 | db01 | 10.77.40.31 | 2 e 2 GiB | PostgreSQL 5432 TCP das aplicações e do par, Redis opcional 6379 das aplicações |
| travessa-db02 | db02 | 10.77.40.32 | 2 e 2 GiB | Extensão de replicação, 5432 TCP do par e das aplicações |
| travessa-lb02 | lb02 | 10.77.40.11 | 1 e 1 GiB | Extensão de entrada, mesmas portas de lb01 |
| — | IP virtual | 10.77.40.9 | Sem VM própria | HTTPS 8443 na entrada que detém o endereço |

Ubuntu Server 24.04 LTS, usuário `oficina` com sudo, acesso SSH 22 TCP somente de .1 em todos os convidados. VRRP usa protocolo IP 112 apenas entre os dois balanceadores. Disco virtual individual inicial de 20 GiB, com margem adicional no banco para cópias e WAL. Antes de retirar uma extensão, identifique o escritor atual. Após a promoção, db02 é o primário. Mantenha-o ligado. Para ensaiar lb02 com cinco convidados, prefira fazer o teste de entrada antes da promoção. No perfil compacto, duas VMs de 2 vCPUs e 2 GiB cada. app01 acumula lb01 e app02 acumula db01. A origem do balanceamento passa a .21. A carga VM do k6 aponta para .10 no padrão.

## Registro a preencher por máquina

Anote onde fica o disco exclusivo, UUID, endereço MAC, IP, impressão digital da chave pública e confirmação de identidade única. Use uma folha privada. Não cole chaves nem senhas. Para cada nó guarde a data da última verificação, qual imagem iniciou, qual pacote recebeu e de que outros nós depende.

1. Use `rede.xml` para a rede privada e `rede.yaml` como modelo de endereço de uma interface. `cloud-init.example` contém um marcador de chave pública que precisa ser substituído para a instalação por imagem. Consulte os capítulos 1 e 2.
2. Remova a saída temporária após instalação e obtenção das imagens. Confira pelo console nome, endereço e ausência de rota externa. A pasta do usuário é `/home/oficina/travessa`. A pasta ativa é `/srv/travessa` sob administração de root.
3. `pacotes` gera uma pasta privada por destino no host. Transfira somente a pasta correspondente e as imagens conforme o capítulo 3. Não carregue a chave privada da autoridade nas VMs. Confira o serviço selecionado antes de iniciar. Nunca suba todas as funções numa VM.
4. Capítulos 4–11 indicam em quais nós observar e desfazer cada experimento. Certifique-se de ter parado a injeção de falhas antes de encerrar. Revise o único nó gravável e preserve a cópia que ainda importa.
5. Desligue por convidado, confirme o estado no libvirt e só então exclua a definição e o disco exclusivo conferidos no inventário. Retire a rede do laboratório por último. Não exclua a rede padrão nem imagens compartilhadas. Para repetir, reconstrua por nó e aplique a prévia do capítulo 12.
```

### Arquivo `registro.md`

```text
# Travessa · caderno de experimentos

Faça uma cópia deste arquivo fora da pasta descartável. Não guarde segredos ou a configuração resolvida aqui. A pessoa que vai repetir a experiência precisa saber onde olhar e como decidir se ela deu errado.

## Condições

- Data e janela em UTC, responsável, nome LAB e capítulo
- Perfil e nós ligados, endereço de entrada, único gravável, posição do seguidor
- Versões, versões do esquema, número de itens e dos recibos, revisão da aplicação
- Processadores lógicos, RAM disponível e espaço antes e depois, concorrência de outros processos
- Cliente, rota, aquecimento, taxa oferecida e duração, amostra válida, número de repetições
- Critério de aprovação e critério para abortar antes de injetar o defeito

| Hipótese | Alteração | Métrica inicial | Resultado | Interpretação | Limitações |
| --- | --- | --- | --- | --- | --- |
| Exemplo medido na revisão. A segunda aplicação pode atender enquanto a primeira falha | SIGKILL em api01 | Duas APIs UP | 3 falhas em 42 sondas, retirada observada em até 1.635 ms | O outro destino continuou útil. A retirada não foi instantânea | Um host, intervalo entre sondas e tempo do comando incluídos |
| Sua hipótese | Uma variável por vez | Valor, unidade e origem | Valor, unidade, tamanho da amostra | O que o resultado permite afirmar | O que ainda precisa de outra prova |
| | | | | | |

Para carga anote VUs, inícios descartados, taxa concluída, erros de transporte, status HTTP, corpo útil, mediana, p95 e p99. Separe a leitura SQL, a API e o HTML. Para a troca de banco, compare cada par de chave e ID confirmado com a resposta SQL. Preserve o conjunto **antes** de reconciliar.

## Matriz de falhas

Use como previsões a confrontar com as suas observações. As linhas de convidados descrevem resultados esperados. Para o plantão, só leia a última linha depois da investigação independente.

| Mudança | O que interrompe | O que ainda pode funcionar | Evidência para decidir | Volta segura |
| --- | --- | --- | --- | --- |
| Identidade repetida de VM | Confiança no acesso ao clone | Matriz desligada e outros convidados | Impressões SSH, UUID, MAC, machine-id | Isolar e recriar o clone |
| Nome errado no TLS | Conexão HTTP autenticada | Resolução e TCP | Verificação de nome falha, nome certo passa | Corrigir nome ou certificado |
| Carga além da capacidade do gerador | Taxa oferecida | Pedidos que iniciaram | dropped_iterations e VUs | Invalidar a amostra e reduzir carga |
| Drenagem de uma bancada | Novas atribuições normais àquela dupla | Outra dupla, pedidos em andamento | Estado, sessões e X-Replica | ready e teste de conteúdo |
| Sessão local | Reconhecer o visitante no segundo nó | Leitura na origem | Mesmo cookie, registro 401, depois Bia 200 | Chaves protegidas e registro compartilhado |
| Processo encerrado | Trabalho em voo naquele destino | Outro destino e banco | Arquivo tempos e estado DOWN | Subir processo e aguardar UP |
| Resposta perdida no POST | Certeza do cliente | Commit no banco | Linhas e recibo consultados pela chave | Reconsultar ou repetir com a mesma chave |
| VM app01 desligada ou atrasada no padrão | Web e API locais ou prazo de resposta | app02 e db01 | Cronologia, sondas e fila no convidado | Reiniciar serviços ou retirar NetEm somente da interface de teste |
| Versão sem prontidão | Avanço da revisão | Segunda bancada anterior | 503 da candidata, mesmo contêiner da outra | Restaurar v1 e testar antes da v2 |
| Replay pausado | Visão atual no seguidor | Escrita no primário e recepção do WAL | Diferença de posições e ausência de verniz | Retomar e esperar o marco |
| DELETE válido | Registro nas duas cópias | Resto do serviço e dump anterior | Ausente na réplica, presente em conferencia | Restaurar em base separada e verificar |
| Parada planejada | Escrita durante a transição | Recibos já replicados | Três comparados e zero divergentes no roteiro | Promover depois de isolar e reconstruir seguidor |
| Receptor separado e queda | Gravação confirmada após separação | Dados anteriores | Um recibo divergente entre quatro no roteiro | Registrar, reconciliar só o caso autorizado e reconstruir |
| Entrada desligada | HTTPS comum | APIs internas | curl de fora da entrada e sondas diretas | Retornar lb01 e verificar o certificado |
| VRRP no convidado | Conexões em curso podem cair | Nova conexão se o outro nó assumir | Dono do IP antes e depois, reconexão | Restaurar um proprietário saudável, remover extensão |
| Coleta desligada | Visibilidade histórica | Tráfego da aplicação | Falta de amostras apesar de 200 na lista | Ligar o coletor |
| Cota esgotada | Nova conexão da segunda API | Primeiro pool, processo vivo | Viva 200, pronta 503 e contagem por aplicação | Repor doze, verificar ambos |
| Incidente 12 | Registrar o que falhou | Registrar o que permaneceu disponível | Cliente, roteamento, dependências, dados | Exigir conteúdo e redundância restaurados |

## Linha do tempo

| Instante UTC | Tempo relativo | Ação ou observação | Evidência | Pessoa responsável |
| --- | --- | --- | --- | --- |
| | 0 | Última leitura útil antes da mudança | | |
| | | Injeção ou primeiro sintoma | | |
| | | Detecção | | |
| | | Primeira leitura útil | | |
| | | Primeira escrita conferida, se aplicável | | |
| | | Integridade conferida | | |
| | | Redundância recomposta e fim da prova | | |

Feche o relatório com impacto percebido, dados perdidos ou incertos, causa, amplificadores, recuperação, tempo sem serviço, comparação com os objetivos, risco restante e ação preventiva com dono e teste de aceitação. Não transforme intervalos sem medição em zeros.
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
 help) echo "lab preparar|construir|iniciar|duplicar|estado|pagina|carga|http|sql|dc|algoritmo|rota|parar"
       echo "caminhos sessao falha rodada replica promover entrada observar limite configurar incidente roteiro dotnet npm shell" ;;
 lab|caminhos|sessao|falha|rodada|replica|promover|entrada|observar|limite|configurar|incidente|roteiro) exec bash "ops/$acao" "$@" ;;
 dotnet) dev api mcr.microsoft.com/dotnet/sdk:10.0.405 dotnet "$@" ;;
 npm) dev web node:26.14.0-alpine npm "$@" ;;
 shell) dev api mcr.microsoft.com/dotnet/sdk:10.0.405 bash "$@" ;;
 *) exit 2 ;;
esac
```

## Quem pode executar o quê

Salvar texto não dá permissão de execução. Marque só os arquivos indicados como executáveis. O prefixo `./` escolhe o programa desta pasta. Antes de rodar, leia o que ele encaminha ao Docker.

```bash
chmod +x db/copiar m ops/caminhos ops/configurar
chmod +x ops/entrada ops/falha ops/gerar ops/http
chmod +x ops/incidente ops/lab ops/limite ops/observar
chmod +x ops/promover ops/repetir ops/replica ops/rodada
chmod +x ops/roteiro ops/sessao ops/sondar vm/pacotes
chmod +x vm/verificar-porta
```

## Uma prova pequena

Peça a versão ao SDK, sem subir o laboratório. Confira se obteve `10.0.405` nos dois caminhos. O segundo usa o mesmo diretório da API. O construtor da tela depende de outro ambiente.

```bash
docker run --rm --user "$(id -u):$(id -g)" -e HOME=/tmp \
  -v "$PWD/api:/work" -w /work mcr.microsoft.com/dotnet/sdk:10.0.405 dotnet --version
./m dotnet --version
```

Se o terminal recusar `./m`, confira a permissão de execução e se a primeira linha foi salva com LF. A versão do SDK prova que o atalho encaminhou o pedido. A prova da aplicação virá com a gravação de dados e a recuperação.

[Sumário](Sum%C3%A1rio.md) · [Voltar à primeira aula](01%20-%20Uma%20oficina%20que%20cabe%20no%20descarte.md) · [Continuar em G · O mapa e a folha de plantão](Montagem%20G%20-%20O%20mapa%20e%20a%20folha%20de%20plant%C3%A3o.md)
