# Resma · da pasta vazia à entrega em Docker

[Plano](README.md) · [Percurso](roteiro.md) · [Aplicação](arquitetura.md) · [Provas](provas.md)

## Contrato do estudante

Na máquina ficam editor, Bash, Docker com Compose para contêineres Linux e o navegador para usar a página. Git é opcional. O editor altera arquivos da pasta do aluno. O Bash chama o Docker. Compilador, CLI do .NET, ferramentas EF, utilitários de rede, cliente SQL, modelos, comparação de resultados, navegador automatizado, coleta de métricas e preparo das imagens executam em contêineres. O primeiro uso de cada dependência requer rede para baixar imagens, pacotes NuGet e modelos. Não exigir Python, Node, .NET, PostgreSQL, Ollama ou GPU no computador do aluno.

O aluno começa em uma pasta vazia e escreve o que o livro mostra, sem clonar uma referência. Cada adição inclui arquivo, diretório, permissões, comando, resultado, falha comum e retomada. No texto, **Máquina A** mantém o servidor em primeiro plano quando necessário. **Máquina B** dispara o cliente. **Dentro de dev** indica uma sessão aberta com `./m shell`. Indicar como sair de cada sessão. As operações abaixo especificam o contrato dos futuros arquivos. Ainda não há comandos de Resma instalados no acervo.

## Três ambientes e uma validação editorial

| Composição proposta | Serviços | Dados e exposição |
| --- | --- | --- |
| `compose.yaml` | `dev` desde o 01, `web` com recarga, `modelo` e `obter` no perfil de IA, `db` desde o 11. Coleta opcional a partir do 33. | Pasta de fontes em `/work`. Volumes do projeto para perfil, banco e pesos. Só a página em loopback. Parar e voltar com o mesmo nome de projeto. |
| `compose.test.yaml` | `testes`, banco novo, cliente de IA controlado e, para a jornada, aplicação e `browser`. | Dados sintéticos reiniciáveis, sem porta pública nem acesso ao banco, chaves ou cache de pesos do estudante. Repetível em paralelo com outro nome. |
| `compose.entrega.yaml` | `proxy`, `app`, `db`, `preparar`, `migrar` e `verificar`. Modelo e preparação de pesos em perfil separado. | Imagem de execução sem fontes. Dados, proteção de sessão e modelos persistem de forma independente. Apenas o proxy recebe tráfego do navegador. |
| `compose.editorial.yaml` | Serviço `livro` e dependências descartáveis. | Reconstrução por passos e provas de integração determinísticas em uma cópia. Usar a convenção entendida pelo [validador do acervo](../../../.github/validar-livro.sh). |

Escolher um nome único por cópia, registrado em arquivo local ignorado e reutilizado nos terminais correspondentes. Distinguir `resma-estudo-<id>`, `resma-teste-<id>` e `resma-entrega-<id>`. Manter os projetos descartáveis independentes. Sem nomes fixos de contêiner, volumes externos compartilhados, montagem do socket Docker ou credenciais de produção. Identificar pelo nome de serviço na rede interna. Um cliente em `dev` consulta `http://web:8080`, enquanto o navegador da máquina usa a porta mapeada para `127.0.0.1`. [Redes do Compose](https://docs.docker.com/compose/how-tos/networking/) e [perfis](https://docs.docker.com/compose/how-tos/profiles/).

## Evolução da bancada

**01 · Abrir a pasta.** Conferir cliente e servidor Docker, versão do Compose, diretório com espaços e usuário que receberá os arquivos. Criar `dev/Dockerfile` a partir do SDK e ensinar uma instrução por vez. Preparar `HOME`, `DOTNET_CLI_HOME` e cache NuGet graváveis, usuário comum e verificação de dono do primeiro arquivo. Atribuir UID/GID do estudante no Linux e tratar permissões do volume de perfil antes de depender do cache. Usar a entrada de [Circula](../../../books/csharp/circula/pt-br/01%20-%20Ferramentas%20e%20primeiro%20programa.md) como referência de ritmo. O perfil é reconstruível. A pasta de trabalho precisa sobreviver à recriação do SDK.

**02–04 · Desenvolver.** Acrescentar `web` ao Compose usando a imagem de desenvolvimento. Escutar na interface do contêiner e restringir a porta na máquina. Explicar a diferença entre uma execução avulsa e `up`. [O comando run não publica as portas por padrão](https://docs.docker.com/reference/cli/docker/compose/run/). Apresentar `dotnet watch` com verificação periódica quando a montagem não entregar mudanças de arquivo. Depurar com teste focalizado, pilha, rastreamento e interrupção do servidor. Como oficina adicional, anexar o depurador à aplicação dentro do contêiner em uma instalação compatível. Manter a investigação principal possível só com terminal e editor.

**05–10 · Modelo local.** Iniciar o servidor Ollama, aguardar a listagem e baixar o modelo por uma tarefa de uso único. Apontar o cliente da tarefa para `http://modelo:11434`. Conferir se o modelo certo aparece, executar uma pequena inferência e registrar o identificador. Somente o servidor monta o volume de pesos. Acompanhar falta de espaço, demora no primeiro carregamento e falta de memória. Sem biblioteca pronta, simular o contrato para estudar a UI. Registrar como pendente a comprovação de inferência real. [Ollama em Docker](https://docs.ollama.com/docker).

**11–15 · Banco e sessão.** Montar o diretório de dados da imagem PG18 em `/var/lib/postgresql`. Criar papéis diferentes para administração, migração e aplicação. Fixar o manifesto local do `dotnet-ef`. Apresentar migração, SQL gerado e leitura por `psql` dentro do serviço. Mostrar os dois terminais durante a concorrência. Separar sessão da aplicação e histórico da empresa. Reabrir a ficha 7 após recriação dos contêineres.

**16–25 · Busca.** Preparar o segundo modelo somente no 17. Registrar modelo e tamanho, gerar o primeiro vetor em CPU e conferir a dimensão antes de criar a coluna. Habilitar `vector` por migração administrativa no 18. Implementar indexação como comando finito da aplicação com retomada. A primeira versão faz busca exata sobre poucos vetores. Medir antes de introduzir um índice aproximado. Limitar paralelismo e permitir descarregar um modelo antes de carregar o outro. Um volume de pesos não representa memória disponível.

**26–35 · Verificar.** Usar relógio controlado e duas conexões independentes. O navegador de prova acessa a aplicação pela rede interna, com imagem e pacote compatíveis. Usar contas fictícias distintas em contextos separados. Instrumentar em perfil próprio. A prova editorial determinística aceita somente dublês explicitamente identificados, dados fixos e vetores controlados. Rodar a avaliação com cada modelo real separadamente, sem confundir uma prova com a outra. [Playwright em Docker](https://playwright.dev/dotnet/docs/docker).

**36–40 · Entregar.** Usar uma composição autônoma, inclusive em uma máquina limpa com Docker. Não herdar fontes, variáveis de desenvolvimento ou volumes do Compose de estudo. Construir uma vez e testar a mesma imagem a ser promovida. A prova padrão roda num destino Docker local independente. A extensão para outra máquina usa registro privado ou transporte de imagem conferida, configuração e volumes próprios. Nenhuma venda, conta de hospedagem ou publicação real será necessária.

## Primeiro o comando, depois o atalho

O aluno cria `m` no capítulo 01 e adiciona cada operação quando aprende seu efeito. As linhas indicam a forma esperada após a criação do serviço correspondente. O script resolve a raiz e o nome do projeto, repassa argumentos literalmente, retorna o código do processo, atualiza `help` e distingue execução interativa de automação. Evitar aliases e comandos que dependam de um SDK instalado no host.

| Primeiro uso | Forma a explicar no terminal da máquina | Atalho a construir |
| --- | --- | --- |
| 01 | `docker compose build dev` e `docker compose run --rm -T dev dotnet --info` | `./m preparar` e `./m dotnet --info` |
| 01 | `docker compose run --rm dev bash` | `./m shell` |
| 01 | `docker compose run --rm -T dev dotnet new sln -n Resma` | `./m dotnet new sln -n Resma` |
| 01 | `docker compose run --rm -T dev dotnet new web --no-https --no-restore -o src/Resma.Web` | `./m dotnet new web --no-https --no-restore -o src/Resma.Web` |
| 02 | `docker compose run --rm -T dev dotnet test Resma.slnx` | `./m testar` |
| 03 | `docker compose up --build web` e `docker compose run --rm -T dev curl -fsS http://web:8080/turno` | `./m web` e `./m turno` |
| 05 | `docker compose --profile ia up -d --wait modelo` e `docker compose run --rm -T obter pull qwen3:0.6b` | `./m modelo texto` |
| 10 | `docker compose run --rm -T dev dotnet run --project tests/Resma.Avaliacao -- --modo gravado` | `./m avaliar gravado` |
| 11 | `docker compose up -d --wait db` e `docker compose run --rm -T dev dotnet tool restore` | `./m banco` e `./m dotnet tool restore` |
| 11 | `docker compose run --rm -T dev dotnet ef database update --project src/Resma.Web` | `./m migrar` somente no estudo |
| 11 | `docker compose exec db psql -U leitura -d resma` com acesso de estudo configurado | `./m sql` |
| 17 | `docker compose run --rm -T obter pull qwen3-embedding:0.6b` com o servidor ativo | `./m modelo vetores` |
| 20 | `docker compose run --rm -T dev dotnet run --project src/Resma.Web -- indexar` | `./m indexar` |
| 30 | `docker compose -p "$TESTE" -f compose.test.yaml run --rm -T browser` após preparar o ambiente isolado | `./m navegador` |
| 33 | `docker compose --profile observar up -d coletor` | `./m observar` |
| 37 | `docker compose -p "$ENTREGA" -f compose.entrega.yaml config --quiet` antes da sequência abaixo | `./m conferir-entrega` |
| Retomada | `docker compose --profile ia --profile observar down` com os perfis já existentes | `./m parar` |

No 01, antes de existir `web`, iniciar o servidor em `dev` com `docker compose up dev` após definir seu comando e mapeamento. Usar `docker compose exec -T dev curl -fsS http://127.0.0.1:8080/turno` no outro terminal. No 03, mover o mapeamento e o processo longo para `web` e devolver `dev` às tarefas de CLI. A página deve indicar essa substituição para evitar duas portas concorrentes. Os exemplos de `obter` pressupõem a entrada `ollama` da imagem e instrução de conexão com o servidor do Compose.

Definir `TESTE` e `ENTREGA` explicitamente quando surgirem, sempre com valor distinto da bancada de estudo. Antes de qualquer descarte, imprimir o projeto e a localização dos dados. `./m parar` conserva o trabalho. A exclusão de volumes fica restrita ao projeto descartável criado pela própria execução. [Comportamento de down](https://docs.docker.com/reference/cli/docker/compose/down/).

## Sequência de entrega que o aluno precisará demonstrar

1. **Construção.** Fixar versões, dependências e manifesto da publicação. Restaurar com lock, testar, publicar em Release e copiar o resultado para o estágio final com runtime e usuário comum. Verificar a revisão, a ausência do SDK, dos pesos, de chaves e da pasta de fontes. Incluir a página no teste. [Build em múltiplos estágios](https://docs.docker.com/build/building/multi-stage/).
2. **Configuração.** Conferir nomes, referências das imagens, rede, permissões e volumes. Provisionar segredos de ensaio por arquivo apenas no serviço consumidor. Gerar a identidade fictícia de operação em tarefa isolada. Proteger chaves de sessão persistidas por ambiente. Configurar TLS local no proxy, origem conhecida e cabeçalhos encaminhados com confiança limitada ao proxy. Não salvar credenciais no Git, na imagem ou no relatório. [Segredos no Compose](https://docs.docker.com/compose/how-tos/use-secrets/), [Identity](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity?view=aspnetcore-10.0) e [proteção de dados](https://learn.microsoft.com/en-us/aspnet/core/security/data-protection/configuration/overview?view=aspnetcore-10.0).
3. **Dados.** Guardar cópia verificável da base anterior. Aguardar o banco, conferir versão e extensão, executar preparação privilegiada e migrador único com SQL revisado ou pacote de migrações. O usuário web não recebe privilégio de mudar o esquema. O migrador deve poder ser repetido com a mesma versão. [Aplicação de migrações](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/applying).
4. **Ativação.** Só encaminhar tráfego após prontidão e um teste funcional. Usar `service_healthy` para dependências contínuas e `service_completed_successfully` para tarefas obrigatórias finitas. O caminho manual permanece disponível sem IA. Com IA habilitada, acrescentar uma verificação separada de existência e inferência de cada modelo. [Ordem de partida](https://docs.docker.com/compose/how-tos/startup-order/) e [vida e prontidão](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/health-checks?view=aspnetcore-10.0).
5. **Recuperação.** Conferir uma proposta criada antes e outra depois da troca. Recuar aplicativo, instruções e geração de vetores conforme o componente que mudou, mantendo esquema compatível. Se a base exigir restauração, primeiro restaurar em outro volume, conferir vínculos e identificar a diferença temporal para reconciliação. Nenhum recuo automático pode apagar a atividade do turno. [Cópia e restauração do PostgreSQL](https://www.postgresql.org/docs/18/backup-dump.html).

## O que precisa de prova durante a escrita

Ensaiar o primeiro uso, a retomada sem baixar novamente os pesos, diretório com espaços, pasta de perfil ainda vazia, troca de terminal, falta de porta, limite de memória, perfil manual, inicialização do zero e atualização. Medir espaço em disco, memória de pico e tempo frio e quente antes de prometer requisitos mínimos. O ensaio preparatório cobriu SDK, runtime e vetores em recortes separados. A entrega completa exige ainda os testes do [mapa de validação](provas.md).
