# O mapa e a folha de plantão

Estes arquivos completam a documentação do projeto. Não é preciso copiá-los para executar a aplicação. Para uma reprodução integral, salve-os também. O primeiro bloco contém outros blocos dentro dele. Ao usar o botão de cópia, mantenha as cercas internas do Markdown.

## O guia que viaja com o código

Localize a coluna que descreve o resultado esperado de cada exercício. Antes de executar um roteiro de recuperação, identifique qual estado inicial ele exige.

### Arquivo `README.md`

````text
# Travessa · Infraestrutura distribuída no meu Linux

Projeto independente da Tucanuvem. A aplicação reaproveita o código autoral de Tarefas do Pátio, inclusive Solid Start, o contrato de itens, categorias e anexos e as restrições do banco. As adições operacionais pertencem a esta pasta. Não é preciso ter o outro projeto. Use apenas registros sintéticos, sem contas, chaves ou serviços externos.

## Mapa de provas

| Capítulo | Pergunta | Alteração e evidência | Contraprova e decisão |
| --- | --- | --- | --- |
| 01 | Posso desfazer? | Inventário e isolamento da ilha | Identidade repetida impede clonar |
| 02 | Em qual salto falhou? | Rede isolada e CA local | Nome diferente recusa o certificado |
| 03 | Quanto custa ler? | Amostra fixa k6, API, SQL e HTML | Descartes invalidam o resultado |
| 04 | A segunda instância recebe pedidos? | Duas duplas web e API, cabeçalho por destino | Sonda de processo sem rota não basta |
| 05 | Quem reconhece o visitante? | Alternância forçada, proteção e cache comuns | Cookie válido e registro local ausente |
| 06 | O POST foi aceito? | Repetição com chave e transação única | Resposta perdida e dois itens sem chave |
| 07 | A versão pode avançar? | Drenagem e expandir esquema | Candidata sem prontidão deve recuar |
| 08 | A cópia já leu a tarefa? | Pausar replay, observar LSN e retomar | DELETE propagado e recuperação de dump |
| 09 | Quem grava agora? | Cercar primário, promover e reconstruir | Recibo ausente em réplica desconectada |
| 10 | A entrada sobrevive? | Parar HAProxy e testar API interna | Endereço indisponível com backends ativos |
| 11 | Onde foi o tempo? | Correlacionar SQL e requisição, repetir a carga | Uma cota comum limita duas instâncias |
| 12 | Consigo repetir? | Segundo passe Ansible, relatório e integridade | Diagnosticar sem consultar a falha injetada |

## Como usar

Linux x86-64, Bash com ferramentas GNU usuais, Docker Engine com BuildKit e plugin Compose, editor e terminal. Use uma conta sem privilégios de root autorizada a operar o daemon **local** e uma pasta sem outras aplicações ou arquivos de ambiente. A primeira construção baixa imagens e pacotes. Não instale SDKs, Node, k6 ou Ansible no seu sistema. Para o percurso de convidados, consulte `vm/inventario.md`. A montagem real das VMs depende de virtualização e autorização administrativa à parte.

Os comandos abaixo são para A, usuário comum, raiz desta pasta. Confira que o contexto é local e que o projeto `travessa-oficina` e suas imagens e volumes não pertencem a outro ensaio. Use um LAB novo, começando por letra, de 1 a 14 caracteres entre a–z e 0–9. Não renomeie a pasta com serviços em uso.

```bash
docker context show
docker compose version
docker compose ls -a
docker volume ls --filter label=com.docker.compose.project=travessa-oficina
docker image ls 'travessa-oficina-*'
export LAB=oficina
bash ops/lab preparar
```

O último comando corresponde a `./m lab preparar`. Escolha uma das formas. Ele prepara o certificado do servidor por seis dias e chaves temporárias em `.estado/$LAB`. A autoridade só vale para os clientes que a recebem explicitamente. Preserve as permissões privadas das pastas externas. O conteúdo inclui segredos, mesmo sendo descartável. Não divulgue o estado, os arquivos de cookies, os pacotes de convidados, os dumps nem a configuração resolvida.

Para estudar, siga o livro na ordem. O quadro abaixo supõe que a preparação já terminou. Os comandos alteram o mesmo projeto. Confira cada evidência antes de ir à próxima linha. A pontuação dos argumentos de `curl`, `docker compose` e `psql` é repassada sem tradução.

| Etapa | Na raiz do projeto, terminal A | Ponto de retorno |
| --- | --- | --- |
| 01–02 | `./m lab dc config -q` | Estado e TLS prontos, nenhum servidor |
| 03 | `./m lab construir`, `./m lab iniciar`, `./m lab carga api` e `./m lab carga web` | Só app01 e db01 |
| 04 | `./m lab duplicar`, `./m lab estado`, repetir cargas | Duas bancadas, use `./m lab algoritmo roundrobin` se experimentou leastconn |
| 05 | `bash ops/sessao` ou `./m sessao` | Redis ativo. Restaurar as rotas antes de prosseguir |
| 06 | `bash ops/falha` ou `./m falha` | As duas APIs prontas novamente |
| 07 | `bash ops/rodada` ou `./m rodada` | Migração expansiva e ambas APIs v2 |
| 08 | `bash ops/replica` ou `./m replica` | db02 em recuperação, replay ativo e dump restaurado em conferencia |
| 09 | `bash ops/promover planejada` ou `./m promover planejada` | Único gravável db02, novo seguidor retorno. Nunca inicie o velho db01 |
| 10 | `bash ops/entrada` ou `./m entrada` | HTTPS acessível novamente |
| 11 | `bash ops/observar` opcional, depois `bash ops/limite` | Atalhos `./m observar` e `./m limite`. Cota da conta volta a doze |
| 12 | `bash ops/configurar`, `bash ops/incidente iniciar`, investigar, `bash ops/incidente recuperar` | Atalhos `./m configurar` e `./m incidente` com os mesmos argumentos |

## Recriar até um capítulo

Para reconstruir **em vez da sequência manual**, comece com nome novo. O número de dois dígitos indica a última etapa a executar, inclusive. `ops/roteiro` interrompe no primeiro erro e deixa o projeto à disposição para investigar. 01 e 02 verificam a preparação local, 03 já compila e mede, 12 inclui o diagnóstico automatizado e o retorno. Para receber o chamado em aberto, pare no 11, execute a configuração e inicie o incidente à mão. Consulte `registro.md`.

```bash
# A, ensaio curto da troca inesperada em outro projeto
export LAB=particao
bash ops/roteiro 09 surpresa &&
  ./m lab sql db02 < db/estado.sql &&
  ./m lab dc ps
```

Se a preparação recusar o nome, pare. Não encerre a bancada anterior para liberar o nome. Só depois de uma execução concluída, confira `echo "$LAB"`, `./m lab dc ps -a` e `docker volume ls --filter "label=com.docker.compose.project=travessa-$LAB"`. O descarte é uma decisão separada, descrita a seguir.

`./m roteiro 09 surpresa` é a forma curta. Para reproduzir a troca planejada, em uma terceira bancada use `LAB=inteira ./m roteiro 12 planejada`. Com pouca RAM, `OBS=0 LAB=leve ./m roteiro 12 planejada` pula a observação com Jaeger, Prometheus e Grafana e as duas cargas dessa etapa. Desligue a anterior primeiro. Uma atribuição antes de um comando altera só aquele comando. Para inspecionar ou parar depois, indique o mesmo nome, por exemplo `LAB=leve ./m lab dc ps` e `LAB=leve ./m lab parar`. Na surpresa, preserve os quatro registros de `.estado/$LAB/confirmados`. Confira o novo recibo da tarefa em `.estado/$LAB/reconciliados`. Para `./m configurar`, use o perfil `padrao` de seis destinos. Reserve o perfil `compacto` para outra bancada.

`ops/base` concentra nomes, pastas, seleção de versões e acesso local. `./m lab http /api/pronta -i` chama o cliente interno em HTTPS. Não há portas no host. Não use `docker compose up` sem nomes, não recrie a ilha durante o ensaio nem reaproveite um volume primário antigo. Os serviços compartilham o mesmo loopback, inclusive Redis e o controle do HAProxy. Use código confiável e dados fictícios. O ambiente não serve para hospedar aplicações reais. Ao medir depois da promoção, `patio_conexoes` conta as sessões PostgreSQL da conta e do nome de aplicação do nó, inclusive a consulta de coleta. Compare com `pg_stat_activity` no banco que está gravando.

Se uma etapa falhar, preserve o erro e as evidências antes de refazer. Confira `./m lab dc ps -a` e `./m lab dc logs --tail 20 api01`. Compare o nome, a etapa, as rotas e a saúde da dependência. Na dúvida, reconstrua em outro LAB. Para o descarte, o comando `bash ops/lab parar` chama `down -v --remove-orphans` no projeto selecionado e apaga inclusive os dados do banco. Revise volumes e projeto antes. Depois de confirmar o encerramento, exclua no gerenciador de arquivos só a subpasta privada daquele LAB e, se desejar, só as marcas de imagem próprias que conferiu. Não execute limpeza global.

## Uma pane de entrada sem parar as APIs

No capítulo 4, logo depois de duplicar as bancadas v1 e antes das mudanças de sessão, use `bash ops/caminhos` ou `./m caminhos`. A experiência requer uma ilha Docker exclusiva e sem tráfego concorrente. Ela compara seis respostas com as identidades de quem atendeu, drena apenas o caminho público da segunda API, depois os dois, e confronta o 503 com as chamadas internas e o HTML. A saída normal e a rotina de emergência recolocam as APIs em rotação. Em caso de interrupção brusca, confira `./m lab estado` e restaure com `./m lab rota app01 ready` e `./m lab rota app02 ready`. Nunca faça o experimento na rede pública.

## O SDK continua livre

Abra o arquivo `m`. A função `dev` monta só a pasta de trabalho correspondente, escolhe o UID e o GID locais para evitar arquivos de root, configura o cache NuGet em `api/.pacotes` e usa terminal interativo quando disponível. Uma instalação no contêiner descartável não instala runtime no host. Exemplos equivalentes, com comandos de leitura que podem ser repetidos.

```bash
# A
docker run --rm --user "$(id -u):$(id -g)" -e HOME=/tmp \
  -e NUGET_PACKAGES=/work/.pacotes -v "$PWD/api:/work" -w /work \
  mcr.microsoft.com/dotnet/sdk:10.0.405 dotnet --info
./m dotnet --info
docker run --rm --user "$(id -u):$(id -g)" -e HOME=/tmp \
  -v "$PWD/web:/work" -w /work node:26.14.0-alpine npm --version
./m npm --version
docker run --rm -it --user "$(id -u):$(id -g)" -e HOME=/tmp \
  -v "$PWD/api:/work" -w /work mcr.microsoft.com/dotnet/sdk:10.0.405 bash
# Após sair do Bash interno com exit
./m shell
```

Aplique o mesmo padrão a `./m dotnet restore --locked-mode` e `./m dotnet build --no-restore` em A. Para a web, `./m npm ci` recria as dependências locais da pasta, `./m npm run build` gera rotas e artefatos e `./m npm run check` confere os tipos. As mudanças de código entram na imagem somente num novo build. Para editar no Zed e rever o efeito, use outro nome de bancada, reconstrua, compare os logs e execute as provas. A opção de polling do SDK atende comandos como `./m dotnet watch build`. Isso recompila arquivos. A bancada não recarrega automaticamente a versão de produção. A depuração usa a revisão no rodapé, `X-Pedido` na resposta direta e logs por contêiner.


## Como ler as pastas

- `web` renderiza a lista e envia o formulário. `api` contém a aplicação .NET e suas provas locais. O nome da montagem Patio e o esquema SQL patio preservam a origem da aplicação.
- `db` inicializa e amplia o banco, copia a base e exibe o estado. `lb` configura a entrada e consulta o socket local. `carga` contém as três leituras permitidas.
- `ops` orquestra os experimentos. `obs` provisiona a coleta e o painel. `ansible` aplica as configurações locais por nome. `vm` contém os arquivos exclusivos dos convidados. A pasta de trabalho gerada não faz parte da distribuição.
- O teste editorial do repositório compara o pacote com a referência. Ele permanece fora do anexo e não é requisito de execução.

## Uma transferência antes da troca

Veja [a passagem de uma versão para outra](diagramas/desenho-07.mmd). No capítulo 5 crie uma tarefa para a cor e use o número devolvido pelo POST. No capítulo 7 use a tarefa 1 original sem anexo e uma bancada exclusiva. A rodada drena a bancada saudável, usa manutenção explícita para recuar da candidata que falhou, grava dados de teste nessa peça, bloqueia leituras incompletas do painel e confirma o corpo inteiro nos dois destinos. Repetir a rodada exige uma bancada nova. Os doze desenhos editáveis estão em `diagramas/`.

No capítulo 6, o cliente passa por TLS e pelo balanceador para recusar quatro formas de chave inválida. A contagem de pedidos continua exigindo o mesmo incremento após os dois atrasos.
````

## Uma planta por capítulo

Os desenhos são texto Mermaid. Compare a primeira e a última planta e aponte uma fronteira que seu primeiro desenho deixou de fora. O livro traz uma versão ilustrada em cada capítulo.

### Arquivo `diagramas/desenho-01.mmd`

```text
flowchart TD
  H[Linux pessoal] --> L[libvirt e QEMU com KVM]
  L --> P[lb01]
  L --> A[app01]
  L --> B[app02]
  L --> D[db01]
  H --> I[Bancada Docker alternativa]
```

### Arquivo `diagramas/desenho-02.mmd`

```text
flowchart TD
  H[Host .1] --> B[Ponte isolada]
  B --> L[lb01 .10]
  L --> A[app01 .21]
  L --> C[app02 .22]
  A --> D[db01 .31]
  C --> D
  D --> E[db02 .32]
```

### Arquivo `diagramas/desenho-03.mmd`

```text
sequenceDiagram
  participant B as Bia
  participant L as HAProxy
  participant W as Node
  participant A as API
  participant D as PostgreSQL
  B->>L: GET /
  L->>W: GET /
  W->>A: GET /api/itens
  A->>D: SELECT
  D-->>A: Tarefa e categoria
  A-->>W: JSON
  W-->>L: HTML
  L-->>B: Página
  B->>L: POST /api/itens
  L->>A: JSON
  A->>D: Transação
  A-->>L: 201 e id
  L-->>B: Recibo
```

### Arquivo `diagramas/desenho-04.mmd`

```text
flowchart TD
  C[Cliente] --> L[travessa.test]
  L -->|página| W1[web01]
  L -->|página| W2[web02]
  L -->|API| A1[api01]
  L -->|API| A2[api02]
  W1 --> A1
  W2 --> A2
  A1 --> D[(tarefas)]
  A2 --> D
```

### Arquivo `diagramas/desenho-05.mmd`

```text
flowchart TD
  C[Cookie protegido] --> K{Consigo abrir o selo}
  K -->|não| E[401 selo]
  K -->|sim| R{Existe o registro}
  R -->|não| F[401 registro]
  R -->|sim| B[200 Bia]
  D[Anel de chaves] --> K
  M[Memória local ou Redis] --> R
```

### Arquivo `diagramas/desenho-06.mmd`

```text
sequenceDiagram
  participant B as Cliente
  participant A as API
  participant D as Banco
  B->>A: POST com chave
  A->>D: Item e recibo
  D-->>A: COMMIT
  B--xA: Prazo do cliente expirou
  B->>A: Repetir a mesma chave
  A->>D: Procurar recibo
  D-->>A: Mesmo id
  A-->>B: 200
```

### Arquivo `diagramas/desenho-07.mmd`

```text
flowchart TD
  A[v1 e v1] --> E[Expandir esquema]
  E --> D[Drenar app01]
  D --> T[Testar candidata]
  T -->|falha| R[Repor v1 em app01]
  T -->|passou| M[v2 e v1]
  M --> V[Validar clientes]
  V --> B[Drenar e trocar app02]
  B --> F[v2 e v2]
```

### Arquivo `diagramas/desenho-08.mmd`

```text
flowchart TD
  C[Commit em db01] --> W[WAL local]
  W --> S[Enviado]
  S --> R[Recebido em db02]
  R --> F[Persistido]
  F --> P[Reaplicado]
  P --> L[Visível em nova leitura]
```

### Arquivo `diagramas/desenho-09.mmd`

```text
flowchart TD
  A[db01 escreve] --> B[Parar admissão de escrita]
  B --> C[Conferir réplica e recibos]
  C --> D[Impedir db01 de servir]
  D --> E[Promover db02]
  E --> F[Redirecionar os clientes]
  F --> G[Gravar pela API e conciliar]
  G --> H[Reconstruir seguidor]
```

### Arquivo `diagramas/desenho-10.mmd`

```text
flowchart TD
  C[Cliente em H] --> VIP[10.77.40.9]
  VIP --> L1[lb01 ativo]
  L1 -. anúncios VRRP .-> L2[lb02 reserva]
  L1 --> A[app01]
  L1 --> B[app02]
  L2 -. após assumir .-> A
  L2 -. após assumir .-> B
```

### Arquivo `diagramas/desenho-11.mmd`

```text
flowchart TD
  H[HAProxy] --> A[API]
  A --> D[(PostgreSQL)]
  A -->|OTLP| J[Jaeger]
  A -->|métricas| P[Prometheus]
  P --> G[Grafana]
  H --> L[Log com X-Pedido]
  A --> L
```

### Arquivo `diagramas/desenho-12.mmd`

```text
flowchart TD
  I[Inventário] --> P[Playbook local]
  O[Pacotes por nome] --> P
  P --> V{Nome confere}
  V -->|não| F[Interromper]
  V -->|sim| D[Copiar para prévia]
  D --> C[Comparar conteúdo]
  C --> S[Repetir e contar mudanças]
```

## Retome a história

Volte ao [capítulo 1](01%20-%20Uma%20oficina%20que%20cabe%20no%20descarte.md), já dentro de `travessa`. Pule apenas a extração e siga com o inventário. Use nomes inéditos para os ensaios. Mantenha separados o caminho em Docker e as operações externas que o livro descreve.

[Sumário](Sum%C3%A1rio.md) · [Voltar à primeira aula](01%20-%20Uma%20oficina%20que%20cabe%20no%20descarte.md)
