# Como provar que o livro continua executável

Uma alteração no capítulo 4 pode quebrar a montagem do capítulo 11, mesmo que o código de referência continue passando. Por isso a unidade de validação é o livro inteiro. A [revisão didática](didatica.md) também verifica explicações, alternativas e resultados observados pelo leitor. Os testes automatizados cobrem apenas parte dessa revisão.

## Reconstrução independente

Para cada criação ou atualização, aplique a [regra permanente](metodologia/montagem.md#regra-permanente-de-reconstrução). A primeira turma parte apenas das páginas e do Docker. Depois de preservar e comparar as entregas, corrija as lacunas e confirme com a segunda turma. Registre a edição testada e os limites. Os testes de referência e do Actions complementam essa prova.

## Abertura pública

A versão pública lê apenas fichas com `access` igual a `public`. Confirme acesso anônimo aos livros próprios e a recusa de capítulos, imagens e anexos das obras arquivadas. Os relatos de leitura autenticada abaixo são históricos.

## Manutenção local

No computador de revisão, instale uma vez com `../tucanuvem/m manutencao --instalar`. Consulte os [requisitos, o agendamento e a remoção](https://github.com/amsterdan-dev/tucanuvem/blob/main/docs/entrega-local.md#manutenção-local). A integração é opcional e não adiciona tarefas ao GitHub Actions.

Continue validando só o livro alterado com `bash .github/validar-livro.sh pasta`. Os estudos de caso e a prova de identidade do Circula usam a mesma [integração local](../.github/laboratorio.sh). O validador desmonta o ambiente da tentativa na saída. Se a execução for interrompida, o gerenciador tenta recolher as sobras e a rotina semanal revisita as antigas.

Para uma prova avulsa, a coordenação pode usar `../tucanuvem/m laboratorio /caminho/compose.yaml servico [comando...]` em cópia descartável com dados fictícios. Use somente receitas revisadas, sem nomes fixos ou recursos externos. Cada chamada recebe um ambiente novo. Para estudar em várias sessões, mantenha os dados pessoais fora dessa bancada. Simule a revisão semanal com `../tucanuvem/m manutencao`.

## Rodar na máquina de revisão

Na raiz do acervo, com Bash, Docker Engine e Compose v2, escolha a pasta de um livro. Execute em uma cópia limpa que você tenha revisado, sem apontar para o ambiente pessoal do aluno. A primeira execução baixa imagens e dependências. Não carregue credenciais da Tucanuvem.

```bash
bash .github/validar-livro.sh ingressos
```

O [executor](../.github/validar-livro.sh) escolhe a receita, cria um projeto Compose com nome próprio e encerra os recursos daquele ensaio. A saída zero indica sucesso. Procure a última etapa, o número de testes e o sinal de cada defeito previsto. Em caso de erro, repita a etapa com o roteiro do README do projeto. Não use limpeza global do Docker. Uma interrupção abrupta pode exigir a limpeza manual **do nome de projeto mostrado no log**.

| Livros | O que é exercitado |
| --- | --- |
| Circula e Pauta | Serviço `livro` de `compose.editorial.yaml` e ensaio adicional com PostgreSQL e duas instâncias. |
| [Doca](../books/csharp/doca/project/README.md) | 35 etapas. Agenda, disputa no banco, transação, reenvio, encerramento de rotas e cobrança de um turno. O texto, a referência e o conteúdo do pacote são comparados na verificação editorial. |
| [Rastro](../books/csharp/rastro/project/README.md) | 40 etapas. Medições, ordenação, persistência, recuperação, replicação, janelas, importação da saída e reprocessamento. O texto, a referência e o conteúdo do pacote são comparados na verificação editorial. |
| [Cofre](../books/csharp/cofre/project/README.md) | Dez montagens do anexo com contraprovas, nove oficinas em C#, PostgreSQL isolado, HTTPS e simulação de S3. |
| [Esteira](../books/csharp/esteira/project/README.md) | Vinte montagens pelo pacote, falha e recuperação por etapa, leitura progressiva, fila, PostgreSQL e ASP.NET Core. Prova de dez milhões e diagnósticos em bancada separada. |
| [Legado](../books/csharp/legado/project/README.md) | Aplicação herdada, caracterização HTTP, migração em lotes, escrita concorrente, recuo da consulta e retirada da coluna antiga com as entregas preservadas. |
| [Razão](../books/csharp/razao/project/README.md) | Movimentos equilibrados em PostgreSQL, bloqueio da conta, repetição após confirmação perdida, estorno e conciliação por venda. |
| [Frota](../books/csharp/frota/project/README.md) | Nó K3s privilegiado descartável em Docker, sem portas do host. Use máquina de estudo exclusiva. Verifica sondas, limites, troca de pods e reversão sob tráfego. |
| [Galeria](../books/csharp/galeria/project/README.md) | ASP.NET Core, GraphQL.NET e PostgreSQL. Verifica uso de SQL, lote por operação, cursor, conflito de revisão, compatibilidade e limite de custo. |
| [Acervo](../books/csharp/acervo/project/README.md) | PostgreSQL e OpenSearch em rede interna. Fichas, permissões, PIT, lote e versões. Mede MRR e ensaia troca de alias e volta após correção. |
| [Placar](../books/csharp/placar/project/README.md) | Redis, ranking, empates, expiração, correção de leituras antigas, perda da projeção durante escritas e reconciliação com PostgreSQL. |
| [Central](../books/csharp/central/project/README.md) | SSE, WebSocket, dois transportes SignalR, concorrência, reconexão e passagem entre instâncias com retomada autorizada PostgreSQL. |
| [Viagem](../books/csharp/viagem/project/README.md) | Agência com Kestrel, HTTP e gRPC, PostgreSQL, RabbitMQ, sinal OTLP no Aspire, interrupção durante a saga e estorno retomado em outro processo. |
| [Condomínio](../books/csharp/condominio/project/README.md) | 16 passos em Docker, duas oficinas, RLS, conta sem privilégios, troca interrompida e entrega paralela confirmada por Kestrel e PostgreSQL. |
| [Conector](../books/csharp/conector/project/README.md) | 16 etapas, SDKs Go e TypeScript gerados de dois contratos, PostgreSQL, assinatura, entrega repetida e conferência pelo portal. |
| [Sonda](../books/csharp/sonda/project/README.md) | Serviço `livro` de `compose.editorial.yaml` e origem `feira` em outro contêiner. Reconstrói os 15 capítulos e testa DNS, TCP, UDP, TLS, HTTP/1.1 e HTTP/2, proxy, cache, CORS, medições e três incidentes no Chromium. O guia traz ensaios complementares de falha e recuperação e de HTTP/3 com Caddy. |
| [Radar](../books/csharp/radar/project/README.md) | Serviço `dev` do Compose e `scripts/validar.sh`. Reconstrói as 15 etapas com o SDK .NET. Testa consultas HTTP no loopback, falhas e recuperação, divisão do cálculo, cancelamento, concorrência, ThreadPool, canais e admissão por escola. As medições de cota e tempo ficam no ensaio manual. |
| [Escala](../books/csharp/escala/project/README.md) | Serviço `livro` em `compose.editorial.yaml` com PostgreSQL descartável. Reconstrói 01 a 15, testa restrições, isolamento, versões, travas, impasses, savepoints, repetição, persistência e dois servidores HTTP. Em `project/`, `bash scripts/ensaio.sh` complementa a prova com reinício real e duas imagens de execução na etapa recuperada. |
| [Virada](../books/csharp/virada/project/README.md) | Serviço `livro` em `compose.editorial.yaml` com PostgreSQL descartável. Reconstrói 01 a 15 e compara 30 arquivos. Em `project/`, `bash scripts/ensaio.sh` testa a CI e `bash scripts/plantao.sh` valida o registro local, a troca sob carga e a reconciliação. |
| [Pátio](../books/csharp/patio/project/README.md) | `bash .github/validar-livro.sh patio` verifica o texto e o conteúdo do pacote sem rede. Na pasta de referência, `bash scripts/roteiro` reconstrói a bancada e ensaia a recuperação. `bash scripts/etapa 10` mantém o incidente em aberto para diagnóstico. |
| [Travessa](../books/csharp/travessa/project/README.md) | `bash .github/validar-livro.sh travessa` confere os capítulos e a paridade do pacote sem rede. Na referência, `LAB=inteira ./m roteiro 12 planejada` e, em outro projeto novo, `LAB=particao ./m roteiro 09 surpresa`. Confira e encerre cada um com o mesmo nome e `./m lab parar`. |
| Almoxarifado | Reconstrução com PostgreSQL, transações, disputas, migrations e snapshot. |
| Expedição, Arquivo, Tarifa, Cotador, Oficina e Reembolsos | `scripts/validar.sh` no ambiente do próprio projeto, etapas e verificações específicas. Os testes vermelhos de TDD têm resultado previsto. |
| Avisos, Vitrine e Ingressos | Banco ou broker do ensaio, cache quando aplicável, perfil de leitura do Ingressos, reconstrução e casos de falha. |
| Balcão | [Montagem do aluno e retomadas](metodologia/balcao.md#correção-local), cliente gerado a partir da API de cada etapa, exercício de tipos, regra do prazo e comparação com os três pacotes. |
| MyMeetings | Montagem de 26 etapas, retomadas após 7, 14 e 20, testes em Release e PostgreSQL, cliente, contrato e Chromium da edição. Consulte a [revisão do Encontros](metodologia/encontros.md#correção-local) para separar essas provas das da referência. |

Nos dois estudos de caso, confira também a solução de referência. Entre em `books/csharp/eshop-on-web/project` ou `books/csharp/mymeetings/project`. O README apresenta os comandos completos de Docker e depois `./m test`, `./m web`, `./m dotnet --version` e `./m shell`. A CI preserva as provas de referência em executores hospedados, com ferramentas instaladas pelos jobs. Elas complementam a reconstrução do livro.

O leitor tem sua própria validação de tipos, build, catálogo e testes. Confira o SHA da main com `node .github/revisao-leitor.mjs` e siga a [seção 4 do guia](../AGENTS.md#4-validar-mesmo-com-apenas-este-repositório). Uma prova de projeto isolada não valida o catálogo.

## Validação editorial

Para mudanças em edições públicas, rode a [conferência de direitos](direitos/README.md) e revise os arquivos de origem antes de atualizar a lista de recursos.

Na raiz do acervo com Node 26, `node .github/editorial.mjs` lê também os rascunhos da coleção. Confere os destinos dos guias, as onze skills, a identidade, o projeto e os capítulos numerados no sumário. No Cofre compara também assinatura, navegação e montagem de cada etapa. Rode [a conferência de capas](capas/README.md#verificar-uma-edição-sem-gravar-no-acervo). O job de validação executa ambos antes do leitor fixado. Para o site, `npm run check` inclui `tests/metodologia.test.mjs`. Quando só existe uma amostra de livros sem o registro do acervo, a comparação com a fauna fica explicitamente dispensada.

A [montagem a partir das páginas](metodologia/montagem.md) compara os nomes, os bytes e a permissão de execução dos arquivos ensinados com a edição. Refaça a trava da web em Docker ao mudar o manifesto, o corte ou a imagem do npm de Pátio ou Travessa.

Asserções estruturais não medem clareza da explicação, força do contraexemplo, autorização de uso, silhuetas parecidas ou gestos interrompidos. Para esses pontos, use [os exemplos](metodologia/exemplos.md) e [os ensaios](metodologia/ensaios.md).

## Oficinas de Arquitetura

O [planejamento do Grade Onze](planejamentos/grade-onze/README.md) está arquivado. A redação foi cancelada e o rascunho permanece local. Os comandos desta oficina pressupõem que a cópia local contenha `books/architecture/grade-onze/project/LABORATORIO.md`. Nessa cópia, na raiz do acervo, rode `bash .github/validar-livro.sh grade-onze`. O ensaio confere as versões intermediárias dos arquivos das oficinas já escritas, a falha esperada de cada teste e o resultado após o conserto. Em uma segunda pasta, o teste do banco parte das páginas, migra até 0001_platform, ensaia a interrupção da edição e restaura uma cópia da base. A primeira parte prossegue com HTTP, contrato gerado, navegador, conflito de edição, captura e verificações da equipe. A prova na história Git, incluindo a reconstrução das imagens rotuladas depois da integração, segue os passos da aula 09. O laboratório usa rede e volume próprios. Se necessário, escolha uma faixa livre com `ONZE_REDE_PROVA`. O catálogo público continua restrito às edições com `access` igual a `public`.

## Seleção no GitHub Actions

Use a [matriz de modernidade](metodologia/modernidade/README.md) para conferir suporte, SDK, runtime e contratos. A matriz de livros admite até seis executores simultâneos. A seleção dos estudos de caso também executa a comparação em .NET 10 e 11. Circula confere o emissor OIDC por TLS e Expedição exercita o cenário de carga com a identidade da etiqueta. A consulta semanal de suporte só lê dados públicos e não altera o catálogo.

O comando `../tucanuvem/m publicar-livros --base PASTA` usa o [seletor](../.github/selecionar-livros.sh) entre a origem do catálogo ativo e a `main`. Conta exclusões e os dois caminhos de uma renomeação. Qualquer arquivo de uma obra com `project/` em `books/csharp/<pasta>/` ou `books/architecture/<pasta>/` entra no cálculo. O nome da pasta identifica o laboratório e deve ser único entre as duas categorias. Sem base comum, testa todos. Em Docker local, os laboratórios rodam em sequência. O [workflow manual](../.github/workflows/acervo.yml) testa todos quando `projects` estiver marcado.

- O [teste do seletor](../.github/testar-selecao.sh) trabalha em um Git temporário. Rode `bash .github/testar-selecao.sh`. Para prever uma comparação **de commits**, execute `bash .github/selecionar-livros.sh HEAD^ HEAD`. Para listar todos, `bash .github/selecionar-livros.sh manual HEAD true`. Esses comandos não disparam o Actions.
- O resultado separa a loja, o MyMeetings e a matriz dos demais projetos. A revisão do leitor é resolvida por execução. Um deploy do leitor não dispara laboratórios no acervo. Na preparação local com base, alterações no workflow, no seletor, no executor ou nas receitas dos estudos de caso selecionam todos os projetos. Uma mudança restrita a este guia não seleciona nenhum. A remoção de um projeto mantendo o livro exige corrigir a perda da referência.
- Cada elemento da [matriz](https://docs.github.com/en/actions/how-tos/write-workflows/choose-what-workflows-do/run-job-variations) recebe um executor. A falha de uma prova permite concluir as outras. O pacote local exige sucesso dos laboratórios selecionados. Confira também o [filtro de publicação](../.github/precisa-publicar.sh).
- O workflow `acervo.yml` é manual e serve apenas para validar. A entrega automática usa `entregar.yml`. A opção `projects` inclui todos os projetos. O código de `project/` fica fora dos arquivos distribuídos.

## Acrescentar um livro

1. Comece pelo [mapa de provas](didatica.md). Crie um projeto independente. Registre a receita de recuperação, os comandos completos e as versões no README. Mantenha o projeto alinhado ao último estado reproduzido pelo leitor.
2. Ofereça `compose.editorial.yaml` com um serviço `livro` que execute a prova completa, ou `compose.yaml` com serviço `dev` e `scripts/validar.sh`. Neste segundo modelo, o executor monta `/work` e `/pt-br` para leitura. Gere os estados em uma pasta temporária. Acrescente ao executor a preparação de dependências se precisar de banco, broker, perfil ou migração. Defina senhas efêmeras. Não monte o socket Docker.
3. Faça a [reconstrução independente](#reconstrução-independente) pelo texto. Confira à parte os anexos opcionais. Compare arquivos com a referência, execute o comportamento e confirme a assinatura do erro proposto. Alterar um teste para aceitar qualquer falha invalida a prova. Confira também CLI, atalhos, ambiente de execução e reinício.
4. Rode a receita inteira. Em cópia descartável, introduza um defeito na aula mantendo o projeto intacto. O processo deve terminar com erro e dizer qual etapa falhou. Desfaça o defeito e prove a recuperação. Livros de C# e Arquitetura com projeto entram na descoberta automaticamente. Para outra categoria com código, estenda a seleção, a receita e os testes de roteamento.

## Alterar um dos dois estudos de caso

No Balcão, use `bash .github/validar-livro.sh eshop-on-web`. O verificador copia os scripts e o registro para a pasta temporária antes de montar os containers, para que uma edição durante a execução não altere o programa em andamento. O [reconstrutor](../.github/casos/reconstruir.py) lê os blocos de arquivos e monta `m` inserindo os ramos antes do caso desconhecido. Mantenha os comentários `# Balcão · comando` e `# Balcão · exercício` que distinguem os acréscimos dos blocos posicionais. Nenhum comando livre do Markdown é avaliado como script de terminal. O exercício de tipos é temporário no 6 e o do relógio no 17.

A API exporta o contrato antes de passar à próxima versão. A [prova da vitrine](../.github/casos/vitrine.sh) usa o lockfile npm do primeiro pacote de retomada, gera cada cliente e confere a compilação. A [comparação dos pacotes](../.github/casos/retomadas.py) verifica também os caminhos e o conteúdo das migrations. Se uma aula mudar, reconstrua as retomadas alcançadas por ela a partir do conteúdo do livro e dos arquivos gerados na etapa. Não empacote o projeto de referência. Faça os ensaios de retomada do sumário em pastas e volumes separados antes de aceitar novos hashes.

No Encontros, rode `bash .github/validar-livro.sh mymeetings`. Os blocos com `# Encontros ·` identificam o atalho, o gerador, os novos casos do atalho e os exemplos de terminal. O reconstrutor lê os dois arquivos de exclusão separadamente. Não execute em lote o texto de um capítulo. A prova compara conteúdo, modo e inventário de cada retomada com o estado acumulado até aquele capítulo. O SDK verifica a montagem do backend. O PostgreSQL recebe os testes no 22 e novamente no 26. O [cliente do Encontros](../.github/casos/encontros.sh) passa por geração e comparação, build e tipos quando a interface ou o contrato muda. A prova da interface usa `bash scripts/test-web.sh` do anexo revisado em outra cópia. O validador compara o gerador de valores locais do capítulo 1 com o da referência, descontando a linha de identificação. Carrega a cópia da referência. Assim, o atalho `m` e o código Bash dos blocos de texto ficam fora da execução no host. Se mudar o gerador, confira os dois arquivos. A presença de um pacote não comprova o funcionamento dos exercícios de operação.

Para atualizar retomadas após revisar o código de cada anexo, trabalhe em uma cópia descartável do acervo. O comando a seguir substitui **somente na cópia** os três arquivos de retomada que já estiverem na pasta montada. Confira a lista de arquivos e o diff antes de trazer os três pacotes de volta. A montagem regular usa a pasta em modo somente leitura e falha se os arquivos estiverem diferentes.

```bash
docker run --rm --network none --user "$(id -u):$(id -g)" \
  -v "$PWD/.github/casos:/scripts:ro" -v "$PWD/books/csharp/mymeetings/pt-br:/livro/pt-br" \
  --tmpfs /etapas:mode=1777 python:3.13-slim \
  python /scripts/reconstruir.py mymeetings --montar --registrar > /dev/null
```

Os registros JSON em [casos](../.github/casos/) guardam SHA-256 dos blocos de cada capítulo e dos pacotes. Uma mudança de prosa já aciona a prova. Uma mudança em bloco ou pacote também exige revisão do registro. O [reconstrutor](../.github/casos/reconstruir.py) usa índices explícitos para os arquivos iniciais e lê os anexos como dados. Não interpreta comandos Bash extraídos do texto. Cada etapa aplica apenas o delta, preservando arquivos gerados, inclusive migrations. A [compilação](../.github/casos/compilar.sh) usa comandos revisados em contêiner separado.

Leia o diff do capítulo, liste o conteúdo de cada pacote alterado e revise os arquivos extraídos antes de aceitar código. Verifique a ordem dos blocos e atualize a receita quando necessário. O hash detecta uma alteração desde a última conferência. Ele não comprova a correção do material. Após essa revisão, gere uma prévia na raiz do acervo. Escolha o valor de `livro` conforme a tarefa.

```bash
livro=mymeetings
registro=".github/casos/$livro.json"
previa=$(mktemp)
bash .github/casos/verificar.sh "$livro" --registrar >"$previa" && diff -u "$registro" "$previa"
```

O `diff` devolve 1 quando encontrou diferenças. Em caso de erro de geração, interrompa. Aceite somente as diferenças que conferiu. Depois substitua o registro e refaça a reconstrução.

```bash
cp "$previa" "$registro"
bash .github/validar-livro.sh "$livro"
```

Inclua a receita e o registro no diff do livro. Não regenere registros na CI para fazer passar uma prova vermelha.

## Travessa · revisão técnica e pedagógica em 18 de dezembro de 2026

[Infraestrutura distribuída no meu Linux](../books/csharp/travessa/pt-br/Sum%C3%A1rio.md) tem doze capítulos. O [mapa de provas](../books/csharp/travessa/project/README.md) associa cada decisão à mudança, ao resultado e ao limite da prova. O [inventário](../books/csharp/travessa/project/vm/inventario.md) distingue as duas topologias em convidados e as extensões temporárias. O [caderno](../books/csharp/travessa/project/registro.md) separa sintomas, evidências e caminho de volta. No último capítulo o chamado aparece antes do diagnóstico.

- Docker local, dados sintéticos, .NET 10, Node 26 e PostgreSQL 18.7. Construção com locks, TLS com nome certo e errado, HTML e API, quatro séries k6, duas bancadas, alternância de sessão antes e depois do Redis. Com uma API interrompida houve três falhas em 42 leituras numa das séries. Uma resposta perdida duplicou a escrita sem chave. Com chave, o efeito ocorreu uma vez e o reuso incompatível foi recusado. A candidata defeituosa não avançou até a segunda aplicação.
- Pausa de replay, atraso, convergência, exclusão propagada e recuperação em outra base. A troca planejada confirmou três de três recibos e voltou a gravar em 5.003 ms em uma das passagens. A interrupção inesperada revelou uma divergência entre quatro em 10.537 ms até a nova gravação, antes da reconciliação. Em ambas, cópia de base nova e seguidor em streaming. O verificador passou a usar descritor separado e conferir a quantidade de recibos processados. A prova de convergência usa um registro de WAL explícito.
- Queda da entrada com duas APIs acessíveis internamente. Uma chamada lenta foi ligada ao log do HAProxy e ao intervalo SQL no Jaeger. Coleta conferida e painel do Grafana localizado. Com cota de uma conexão a segunda aplicação respondeu 200 na vivacidade e 503 na prontidão. No incidente, HTML indisponível e API útil. Recuperação verificada com conteúdo, contagem e vínculo entre recibos e itens.
- KVM confirmado por QEMU 8.2.2 em uma máquina pausada de 128 MiB sem disco nem rede. Validados disco QCOW2 com base, XML da rede, configurações Compose dos seis destinos padrão e dos dois compactos e sintaxe de Keepalived para os dois pares. O ensaio compacto detectou cópia repetida de um arquivo somente leitura em app02, corrigida na geração. Dois passes do Ansible Core 2.20.2 em diretórios locais, conferência dos seis destinos, segunda passagem sem alterações e prova de limite por host.
- Pacote com 67 arquivos conferidos byte a byte, sem o estado privado. Bash verificou 69 blocos de comando e Mermaid 11 reconheceu 12 diagramas. Leitor fixado em `82fb87d`, Node 26, sem R2. A prévia passou nos 11 testes, com 20 edições, 326 páginas, 804 links internos e 75 arquivos. Chromium a 390 e 1366 px conferiu as 20 capas, os 12 capítulos, os 84 blocos, cópia, retorno e download.
- Sem instalação de uma frota Ubuntu, tráfego entre convidados, prova de firewall, SSH real, injeção de latência em placas, eleição VRRP ou movimentação de IP. Os procedimentos de campo exigem convidados descartáveis. Não houve alteração de interfaces, DNS ou regras do host, nem acesso a uma VPS. As medidas locais não representam uma previsão de disponibilidade de provedor.

## Pátio · revisão técnica e pedagógica local em 18 de dezembro de 2026

[Minha primeira VPS em produção](../books/csharp/patio/pt-br/Sum%C3%A1rio.md) tem dez capítulos e um guia rápido. O [mapa de provas](../books/csharp/patio/project/README.md) registra o limite entre a bancada e a máquina administrada pelo leitor. Em cada etapa, exigir uma decisão observável, uma contraprova e um caminho de volta. A revisão diferenciou retorno HTTP de HTML útil, conta de migração de conta da aplicação, saúde do processo de alcance pelo proxy e retorno de imagem de restauração de dados. Os exercícios do caderno preservam os comandos completos e a referência executável.

- A bancada Docker compilou os projetos com locks, exerceu SSR, criação e anexo, negou conexão ao vizinho e DDL, publicou e reverteu só Tarefas. O bloqueio SQL produziu 503, espera `Lock` e retorno a 200. Com outra porta na API, a página devolveu 500, a entrada da API 502 e o Catálogo continuou gravando. Chromium a 390 px criou itens nas duas interfaces após a recuperação.
- Dois dumps e anexos sintéticos restaurados em PostgreSQL novo, validação do conteúdo ordenado e das permissões e escrita posterior com novos IDs nos dois bancos. O relógio começou com a leitura do cofre restic local e terminou na verificação das aplicações. Foram observados 8, 9, 12 e 28 segundos em execuções com amostras e carga distintas. Isso não mede o RTO de uma VPS. Promtool aceitou as quatro regras. Três alvos responderam e as oito expressões do painel produziram valores. O exportador de teste trata a montagem da bancada separadamente.
- No diretório de referência, `bash scripts/testar-entrega` exercita o script real de troca de versões em um contêiner sem rede e sem acesso ao socket do host. Docker e curl dentro dessa prova são simulados. Ela exige rejeição de entrada inválida, exclusão mútua, preservação do estado se o pull falhar, recuo automático por revisão divergente e retorno manual por digest. A mensagem de falha de validação da versão candidata é intencional. Exija o código de saída zero do conjunto.
- O anexo selecionado contém 65 arquivos conferidos byte a byte. A configuração dos projetos Compose passou em `config -q`. O workflow passou em actionlint 1.7.9 com ShellCheck desabilitado. `bash -n` conferiu 67 blocos do livro e os scripts Bash. Mermaid 11 reconheceu os 11 diagramas. O texto explica cada fluxo também para leitura sem renderização.
- Leitor fixado em `82fb87d` com Node 26, sem R2. Numa cópia descartável com o Pátio visível o `npm run check` passou nos 11 testes, com 19 edições, 313 páginas, 766 links internos e 73 arquivos. Em 390 e 1366 px o Chromium verificou as 19 capas, as 11 páginas do percurso, retorno ao índice, paridade de 83 blocos, cópia e integridade do download. Antes da publicação, o catálogo com o Pátio em `draft` manteve os 18 livros públicos anteriores.
- Não houve contratação, instalação em VM, SSH ou filtragem reais, abertura pública de portas, emissão ACME, alteração de DNS, envio ao GHCR, execução hospedada do workflow, acionamento do timer ou webhook, transferência SFTP ou troca de tráfego. A proteção de rede e a reconstrução integral do servidor exigem um segundo ambiente autorizado.

## Virada · conclusão em 18 de dezembro de 2026

O livro foi montado e testado por etapas, sempre em Docker. `bash .github/validar-livro.sh virada` cobre compilação, CLI, integração HTTP em Kestrel, recibos, divergência no lock, decisões e paridade com a referência. A recuperação de 01 a 15 em pasta temporária gerou 272 arquivos somando todos os estados. Cada arquivo coincidiu com a versão da etapa e os 30 finais com a referência. A repetição sobre o destino 07 existente foi recusada.

`bash scripts/plantao.sh` cria um projeto exclusivo com duas imagens aprovadas pela CI e recuperadas por digest. Verifica TLS, reaplicação, compatibilidade nos dois sentidos, parada curta com 502, drenagem com 201, recusa de destino indisponível e mudança de tráfego. O canário com falha teve dez erros em dez pedidos e controle limpo. A rotina voltou à azul com retorno 23 e confirmou os 81 aceitos no SQL. Na nova passagem sem falha, promoveu a verde com retorno zero e conferiu 96 aceitos. Os totais incluem a carga concorrente e variam. A auditoria devolveu 27 ao suprimir uma trilha e também ao duplicar a amostra em ensaio separado. A seleção do Actions usa o executor editorial. O ensaio de infraestrutura roda separadamente em máquina com Docker local.

A prévia descartável com Node.js 26, leitor `82fb87d` e `TEST_R2` desligado passou nos 11 testes com 18 edições, 301 páginas, 731 links internos e 71 arquivos. Em 390 e 1366 px, o Chromium conferiu os 176 blocos de código, a cópia do primeiro de cada aula, os retornos ao sumário e as 18 capas. A edição contém texto e código originais e a ilustração gerada para a Tucanuvem. Não houve leitura-piloto humana.

## Virada · primeira parte local de 18 de dezembro de 2026

`bash .github/validar-livro.sh virada` recompôs as seis etapas e confirmou 15 arquivos idênticos à referência. O ensaio manual verificou comandos completos e atalhos, falha de rede, queda e recuperação do banco, conflito e repetição por HTTP, confirmação externa por SQL, divergência de lock e execução sem root. A recuperação individual da etapa 05 e a de todas as etapas em outra pasta funcionaram. Uma segunda recuperação no mesmo destino foi recusada.

`bash scripts/ensaio.sh` confirmou duas recusas de revisão com retorno 13 e duas aprovações com retorno zero e uma reserva cada, comparando a entrada direta e o atalho. Na cópia recuperada de 06, a regressão de repetição devolveu 409 e interrompeu a CI com 15. Após a correção, o recibo voltou a 200 e a mesma prova passou. Os ensaios ficaram na máquina local.

Na prévia descartável com o leitor `82fb87d`, Node.js 26 e `TEST_R2` desativado, os 11 testes passaram com 18 edições, 292 páginas, 713 links internos e 71 arquivos. Chromium conferiu os 71 blocos, cópia do primeiro de cada capítulo, navegação e capas em 390 e 1366 px. O original com `access: draft` manteve exatamente o catálogo público do Escala, com 17 edições e 355 arquivos. A publicação, a leitura-piloto e os capítulos 07 a 15 estão pendentes.

## Escala · conclusão local de 18 de dezembro de 2026

A reconstrução com `bash .github/validar-livro.sh escala` testa os capítulos 01 a 15 em Docker. Os 28 arquivos coincidiram com a referência. `bash scripts/ensaio.sh` extraiu todas as etapas e executou a última com PostgreSQL novo, reinício real e dois balcões em contêineres separados. A auditoria após os reenvios encontrou duas decisões, uma pessoa ativa e um recibo. Na cópia com o defeito proposital, uma recusa devolvida como HTTP 200 fez o teste parar com 41. Consulte o [guia do projeto](../books/csharp/escala/project/README.md) para reproduzir os ensaios e entender os limites.

Com o leitor fixado em `82fb87d`, Node.js 26 e `TEST_R2` desligado, a cópia autorizada só para prévia passou nos 11 testes de `npm run check`. Foram conferidas 17 edições, 285 páginas, 700 links internos e 70 recursos. O Chromium abriu as 15 aulas em 390 e 1366 pixels e comparou os 160 blocos com os originais. A capa de Escala usa `#17654A` com contraste de 6,42 para 1. O compositor reproduziu as 17 capas. Enquanto a ficha era um rascunho, o índice dos outros 16 títulos manteve o mesmo SHA-256. A edição liberada para distribuição inclui o Escala como 17º livro.

## Abertura da biblioteca em 18 de dezembro de 2026

[Catálogo `d27b96f`](https://github.com/caranguejo-mg/tucanuvem-library/actions/runs/50254574359) e [leitor `6aea944`](https://github.com/caranguejo-mg/tucanuvem/actions/runs/50257514992). A conferência em Docker passou nos 11 testes do leitor, com 16 edições, 269 páginas, 669 links internos e 69 recursos. O identificador calculado coincidiu com o catálogo ativado no R2. No domínio público, sem login, foram conferidos os 16 sumários e capas, a busca e última aula do Radar, um anexo de cada estudo de caso e a recusa das antigas rotas de sumário das 46 edições arquivadas.

## Conferência local de 18 de dezembro de 2026

- O [Radar](../books/csharp/radar/project/README.md) foi montado a partir do Markdown nas 15 etapas. O executor validou as falhas esperadas e os 24 arquivos finais. A recuperação isolada foi conferida de 01 a 15.
- A conferência das [16 capas](capas/README.md) verificou título, contraste, fontes de ilustração, fundos exclusivos e reprodução em Docker. A troca temporária do fundo de Pauta pelo de Circula foi rejeitada. Em Balcão e Encontros foram conferidos os novos títulos nos identificadores de origem, preservando os dois espaços após `#` exigidos pelo leitor fixado. O reconstrutor conferiu os blocos e anexos dos 25 e 26 capítulos, respectivamente, sem mudar os registros. A alteração editorial preservou os dois projetos. A compilação integral desses dois estudos não foi repetida nesta rodada.
- No leitor `e68a6a07b54abd9d4ecb593531bfae75e02f7d6f` com Node 26 em Docker, os 14 testes de `npm run check` passaram com `TEST_R2` desligado. A cópia local contém 39 livros, 62 edições, 1353 páginas e 26925 links internos verificados. As 16 imagens de C# foram conferidas com e sem sessão e em Chromium a 390 e 1366 pixels. Nenhuma publicação foi feita nesta conferência.

## Resultados locais de 17 de dezembro de 2026

O seletor enumerou 12 livros na matriz e os dois estudos de caso nos jobs próprios. O teste de seleção e a verificação estática do YAML com actionlint passaram. A revisão fixada do leitor, `e68a6a07b54abd9d4ecb593531bfae75e02f7d6f`, passou no `npm run check` em Node 26 no Docker, com 14 testes. O catálogo da cópia local continha 37 livros, 14 de C# e .NET, sem arquivos de `project/`. A execução local não exercitou o serviço do GitHub nem o R2.

| Livro | Evidência da execução em Docker |
| --- | --- |
| Circula | 18 etapas e prova entre instâncias. A verificação de prontidão agora admite que o banco termine de subir depois da API. |
| Pauta | 16 etapas e prova concorrente em PostgreSQL com um vencedor e uma precondição recusada. |
| Almoxarifado | 16 etapas. As seis migrations e o snapshot conferem após normalizar os horários de geração. |
| Expedição | 18 etapas e 37 testes na última. O roteiro cria o log antes de iniciar o processo filho. A prova de contrato detectou peso incorreto mesmo sem mudança de esquema. |
| Arquivo | 12 etapas e 18 testes na última. |
| Tarifa | 48 estados de TDD conferidos, inclusive as falhas previstas. O último tem 50 casos. |
| Cotador | 13 etapas e 59 casos na última. O defeito de arredondamento escapa no capítulo 11 e é detectado no 12. |
| Oficina | 13 etapas, 60 casos na última e 13 defeitos detectados. |
| Reembolsos | 13 etapas, 63 casos na última e 13 defeitos detectados. |
| Avisos | 13 etapas, 52 casos na última e 13 defeitos detectados. O servidor de teste isola a contagem de efeitos das políticas de repetição, que têm provas próprias. |
| Vitrine | 13 etapas, 44 casos na última e 13 defeitos detectados. |
| Ingressos | 13 etapas, 49 casos na última e 13 defeitos detectados. |
| eShopOnWeb e MyMeetings | [Auditoria de origem, capítulos, anexos e provas](auditoria-estudos.md). |

Os números descrevem esta execução. Confira os roteiros existentes antes de reutilizá-los. Em máquinas com pouco espaço para redes Docker, rode um livro por vez e aguarde a limpeza do ensaio anterior.
