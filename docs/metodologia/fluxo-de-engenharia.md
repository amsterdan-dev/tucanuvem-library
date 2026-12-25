# Fluxo de engenharia nos projetos da Tucanuvem

Este guia define como ensinar trabalho em equipe nos livros com projeto executável da Tucanuvem: histórico de commits, revisão por pull request (PR), registros de decisão arquitetural (ADRs), glossário de domínio e proteção verificável da branch principal (`main`). Ele consolida o [plano de engenharia](plano-fluxo-de-engenharia.md) após o protótipo local dos capítulos 01 a 03 do Balcão.

## Quando aplicar e quando não aplicar

Aplique este fluxo ao **criar um novo livro com projeto de código** ou ao **revisar de forma substantiva o percurso de engenharia** de uma obra existente. Adote de forma gradual, respeitando o ritmo de cada livro e evitando migração em lote dos projetos já publicados.

**Não aplique** este fluxo em tarefas fora do percurso de engenharia do código:
- criação, ajuste ou revisão de capas, espécies, cores e animações (use [tucanuvem-cover](../../.agents/skills/tucanuvem-cover/SKILL.md) e as skills do leitor);
- correções ortográficas, tipográficas ou ajustes isolados de prosa sem impacto no projeto;
- gestão de credenciais, deploy da Railway, ativação de volume ou regras administrativas dos repositórios oficiais da Tucanuvem.

## Onde o histórico mora

| Lugar | Função | Regra obrigatória |
| --- | --- | --- |
| Acervo em `books/<categoria>/<livro>/` | Guardar páginas, anexos, licenças e `project/` de referência | Nunca incluir repositório `.git` aninhado dentro de `books/` |
| Pasta de trabalho do estudante | Reconstruir o projeto pelas páginas e executar em Docker | O percurso principal deve funcionar sem conta no GitHub; ofereça Git no contêiner SDK quando o aluno não quiser instalar Git no host |
| Laboratório remoto descartável no GitHub | Ensaiar Actions, PRs e proteção real da `main` em raiz própria | Só criar ou alterar com autorização explícita, sem vínculo com produção e sem dados reais |
| Repositório didático público (opcional) | Publicar histórico navegável com PRs e tags de obras que justifiquem manutenção contínua | Exige decisão separada, apenas com material liberado e paridade com o livro |

No protótipo em .NET 10, confirmamos que `mcr.microsoft.com/dotnet/sdk:10.0.405` já inclui `git 2.43.0`. Assim, o aluno consegue executar `git` dentro do mesmo contêiner usado para compilar e testar, com `--network none`, `--user "$(id -u):$(id -g)"` e `-e HOME=/tmp` (acrescentando `-c safe.directory=/workspace` se o UID divergir). Mostre sempre o comando completo antes de propor um atalho em `./m`.

## Como uma mudança atravessa o livro

1. **Comece pelo incidente e pelo vocabulário.** Registre quem é afetado, a regra de negócio, um exemplo aceito e um recusado. Dê nomes estáveis aos termos no [modelo de glossário](engenharia/glossario-modelo.md) e desenhe fronteiras de contexto quando duas áreas precisarem se entender.
2. **Abra uma branch curta.** Desde a primeira aula prática, informe a base, o objetivo e o que fica fora da mudança. Leia o `git diff` antes de adicionar arquivos ao índice.
3. **Produza evidência antes de encerrar.** Escreva um teste que detecte o defeito específico, observe a falha esperada, corrija e repita. Escreva um ADR usando o [modelo de ADR](engenharia/adr-modelo.md) somente quando houver alternativas reais com custos relevantes; nunca exija ADR para alterações triviais.
4. **Guarde o avanço com intenção clara.** Faça commits pequenos seguindo [Conventional Commits](https://www.conventionalcommits.org/en/v1.0.0/). Cada etapa executável precisa ter um ponto de retomada reproduzível.
5. **Revise um conjunto coerente em PR.** Agrupe capítulos compatíveis em um PR revisável e reversível em conjunto usando o [modelo de PR](engenharia/pull-request-modelo.md). Uma falha controlada faz parte do aprendizado na branch; integre na `main` somente após a correção.
6. **Integre por squash, confira e marque.** Após o squash na `main`, compare a árvore final com a ponta da branch (`git diff` deve sair vazio), repita as provas no commit integrado e crie uma tag de edição e etapa (por exemplo, `balcao-ed1-cap-03`). Reverta mudanças integradas por outro PR e nunca mova tags publicadas.

**Retomada sem conta GitHub.** Como o squash condensa os commits da branch em um único commit na `main`, a tag da `main` marca o estado integrado do PR. Para capítulos intermediários dentro de um PR agrupado, preserve o passo a passo por capítulo e o mapa de arquivos; se a obra prometer checkout intermediário, crie tags intermediárias antes de apagar a branch, diferencie-as das tags da `main` e prove o checkout em um clone limpo.

## Mapa de engenharia e distinção de evidências

Nas obras que adotarem este fluxo, mantenha `project/docs/mapa-de-engenharia.md` (ou seção equivalente vinculada no `project/README.md`) com as colunas obrigatórias:

`| Etapa | Estado de partida | Regra ou garantia | Mudança | Prova | Defeito controlado | Recuperação | Marco | Origem da evidência |`

Identifique sempre a origem da evidência sem misturar categorias:
- **Falha induzida:** defeito proposital na branch com asserção específica falhando.
- **Revisão simulada:** revisão conduzida localmente pelo aluno ou autor sem servidor remoto.
- **Revisão de agente:** parecer gerado por agente independente em auditoria.
- **Aprovação humana:** revisão feita por uma pessoa elegível.
- **Proteção remota não verificada:** rótulo obrigatório sempre que as regras do GitHub ainda não tiverem sido provadas em um laboratório hospedado autorizado.

## Proteção da main no laboratório

Os modelos declarativos ficam em [ruleset-main.json](engenharia/ruleset-main.json) e [ci-laboratorio.yml](engenharia/ci-laboratorio.yml). Os workflows em `project/.github/workflows/` são exemplos do livro; no laboratório separado, a pasta do projeto vira a raiz para que o GitHub Actions os reconheça.

### Ordem de ativação

1. **Base:** criar `main` com um commit vazio, exigir PR, bloquear exclusão e push forçado, exigir resolução de conversas, restringir a squash e manter `bypass_actors` vazio.
2. **Primeiro PR:** incluir modelo de PR, proposta de ruleset, workflow mínimo (`pull_request` com `opened`, `edited`, `reopened`, `synchronize`, `permissions: contents: read`, ações fixadas por SHA e dados fictícios) e primeira prova executável.
3. **Checks obrigatórios:** executar primeiro os jobs para registrar nomes e origem no repositório. Exigir `Verificar titulo do PR` e o agregador `Qualidade final` (`if: always()`), que falha diante de erro, cancelamento ou ausência de prova obrigatória. Tratar PR só de documentação explicitamente dentro do job de código para não deixar verificações pendentes nem permitir bypass por job pulado.
4. **Progressão:** acrescentar integração, contrato, arquitetura e navegador conforme cada promessa entrar no livro, sempre provando antes que a versão defeituosa falha.
5. **Verificação:** comparar as regras efetivas da branch na API do GitHub com a configuração pretendida e repetir a conferência ao mudar nomes ou dependências dos jobs.

| Perfil | Regra de aprovação |
| --- | --- |
| Estudo individual (padrão do modelo) | PR, resolução de conversas e checks obrigatórios; `required_approving_review_count: 0`; a própria pessoa registra sua revisão |
| Equipe com revisor elegível | Mesmas regras com pelo menos `1` aprovação independente, invalidação após novos pushes e revisão de responsáveis para workflows e regras |

### Testes de aceitação no servidor (Etapa 3)

Somente em laboratório descartável autorizado, sem vínculo com produção:
1. Push direto na `main` recusado pela regra de PR (não por erro de autenticação), mantendo o SHA intacto.
2. PR pronto para revisão (não rascunho) com defeito lógico bloqueado pelo check obrigatório na asserção esperada.
3. Correção no mesmo PR libera o teste, enquanto título fora de Conventional Commits ou conversa aberta continua bloqueando.
4. PR alterando somente `docs/glossario.md` conclui verde sem checks pendentes, enquanto um erro real de compilação em outro PR continua bloqueando.
5. Merge por squash entra após cumprir todas as regras, repete o teste na `main` e permite checkout da tag em clone novo.

## Modelos da Tucanuvem

Todos os modelos abaixo são próprios da Tucanuvem e podem ser adaptados ao vocabulário de cada livro:
- [Modelo de Pull Request](engenharia/pull-request-modelo.md)
- [Modelo de ADR](engenharia/adr-modelo.md)
- [Modelo de Glossário e Fronteiras](engenharia/glossario-modelo.md)
- [Modelo de Ruleset da main](engenharia/ruleset-main.json)
- [Modelo de Workflow de CI do Laboratório](engenharia/ci-laboratorio.yml)

## Evidência do protótipo local · Balcão 01–03 (25/12/2026)

Executado em cópia descartável fora de `books/`, partindo exclusivamente das páginas publicadas de *Carrinho, estoque e pedidos com ASP.NET Core* (`01` a `03`) e preservando `AVISO-MIT.txt` (eShopOnWeb MIT + Tucanuvem MIT). Nenhuma alteração foi feita em `books/csharp/eshop-on-web/`.

| Verificação | Comando / estado | Resultado observado |
| --- | --- | --- |
| Git sem instalação no host | `mcr.microsoft.com/dotnet/sdk:10.0.405` com `git init -b main` e `git status -sb` | `git 2.43.0` presente na imagem SDK; `git status` funcionou com `--user "$(id -u):$(id -g)"` e `-e HOME=/tmp` (`rc=0`) |
| PR 1 · Fundação (caps. 01–02) | Branch `chore/fundacao-laboratorio`, squash `2fae919`, tag `balcao-ed1-cap-02` | `dotnet restore --locked-mode` e `dotnet build -c Release` com `0` avisos/erros; runtime `aspnet:10.0.16` respondeu `200` em `/health/live`, `404` em `/api/catalog` e `405` em `POST /health/live`; diff pós-squash vazio |
| PR 2 · Falha controlada (cap. 03) | Branch `feat/limite-de-estoque`, commit `5021d76` com `quantity < Available` em `Product.cs` | `./m dotnet test Shop.slnx --no-restore` saiu com `rc=1` (**7 total, 5 passaram, 2 falharam**): falharam exatamente `OnlyAnActiveProductWithEnoughStockCanBeReserved` (`Assert.True(product.CanReserve(1))`) e `CanReserveChecksStateAndQuantity(True, 1, 1, True)`; os 5 casos de recusa (`quantity: 2, 0, -1`, `available: 0`, `active: false`) continuaram passando |
| PR 2 · Correção e HTTP (cap. 03) | Commit `20334bf` trocando `<` por `<=` (diff de 1 linha) | `./m dotnet restore --locked-mode` e `./m dotnet test --no-restore`: **7/7 aprovados** (47 ms); `GET /api/catalog` retornou os 2 produtos (caneca `price: 8.50`, `available: 20`) e `GET /health/live` manteve `{"status":"ok"}` |
| Squash, paridade e retomada sem conta | Squash `976369f` (`feat(catalogo): permitir a reserva da última unidade`), tag `balcao-ed1-cap-03`, clone limpo em outro diretório | `git diff feat/limite-de-estoque main` vazio; testes no commit squashed **7/7 aprovados**; no clone limpo, `checkout balcao-ed1-cap-02` compilou sem `Shop.Domain` e `checkout balcao-ed1-cap-03` passou **7/7** em Docker sem acesso ao GitHub |
| Título, PR só de docs e ruleset | Regex Conventional Commits, branch `docs/ajustar-glossario` e validação JSON | Título válido aceito, `ajuste estoque` recusado; branch alterando só `docs/glossario.md` detectada como `code=false` sem checks pendentes; `ruleset-main.json` JSON válido com `bypass_actors: []` |
| Validador editorial e falhas controladas | `node .github/editorial.mjs` no acervo e em cópia descartável | 35 livros, 12 skills e 637 arquivos de montagem aprovados; na cópia descartável, falhou especificamente com `destino ausente` (link quebrado no guia), `mapa de engenharia incompleto` (obra adotante sem colunas obrigatórias) e `Git aninhado` (`.git` dentro de `books/`), voltando a passar após cada recuperação |
| Descoberta sem histórico (2 agentes independentes) | Cenário positivo (planejar novo livro de código C#/.NET) e controle negativo (revisar/corrigir capa publicada), sem citar `tucanuvem-engineering` nos pedidos | O agente do livro de código localizou `tucanuvem-engineering`, `fluxo-de-engenharia.md`, os 5 modelos e a restrição `proteção remota não verificada`; o agente da capa selecionou `tucanuvem-cover` e identificou `tucanuvem-engineering` como expressamente vedada para correção de capa |
| Compose com rede própria no host | Remoção seletiva de 32 redes órfãs sem contêineres (sem `prune` global), conferência de `tucanuvem-limpeza.timer` (`active`) e `docker compose -p piloto-balcao-compose up --build -d` | Rede `piloto-balcao-compose_default` criada com sucesso; `/health/live` (`200`) e `/api/catalog` (2 produtos) conferidos; desmontagem limpa com `docker compose down -v --rmi local` |

## Evidência da prova hospedada · Etapa 3 (25/12/2026)

Executada no repositório público descartável [amsterdan-dev/tucanuvem-lab-balcao](https://github.com/amsterdan-dev/tucanuvem-lab-balcao) (squash-only, sem vínculo com produção nem com `books/`). Ruleset `30492491` (`Proteger main do laboratorio`) ativo em `refs/heads/main` com `bypass_actors: []`, `deletion`, `non_fast_forward`, `pull_request` (`required_approving_review_count: 0`, `dismiss_stale_reviews_on_push: true`, `required_review_thread_resolution: true`, `allowed_merge_methods: ["squash"]`) e `required_status_checks` (`strict_required_status_checks_policy: true`, contextos `Verificar titulo do PR` e `Qualidade final` com `integration_id: 15368`), conferidos por `GET /repos/amsterdan-dev/tucanuvem-lab-balcao/rules/branches/main`.

**Ajuste descoberto no Actions.** Na primeira execução do PR #1 ([51770172320](https://github.com/amsterdan-dev/tucanuvem-lab-balcao/actions/runs/51770172320)), o NuGet falhou com `IOException: 'NuGet-Migrations'` porque `docker run --user "$(id -u):$(id -g)"` em `ubuntu-latest` não tinha `-e HOME=/tmp`. A correção foi aplicada no PR #1 ([51770538740](https://github.com/amsterdan-dev/tucanuvem-lab-balcao/actions/runs/51770538740)) e incorporada ao modelo [ci-laboratorio.yml](engenharia/ci-laboratorio.yml).

| Ensaio no servidor | Referência / execução | Resultado verificado |
| --- | --- | --- |
| PR #1 · Fundação e ativação dos checks | [PR #1](https://github.com/amsterdan-dev/tucanuvem-lab-balcao/pull/1) · [51770538740](https://github.com/amsterdan-dev/tucanuvem-lab-balcao/actions/runs/51770538740) · squash `260a0b7` · tag `balcao-ed1-cap-02` | Os três jobs passaram (`Verificar titulo do PR`, `Build e testes`, `Qualidade final`); checks obrigatórios ativados no ruleset `30492491` antes do primeiro merge |
| 1 · Push direto na `main` | `git push origin main` sobre `260a0b7` | Recusado pelo servidor com `GH013: Repository rule violations` (*Changes must be made through a pull request* e *2 of 2 required status checks are expected*); SHA remoto da `main` permaneceu `260a0b7` |
| 2 · PR #2 pronto com `quantity < Available` | [PR #2](https://github.com/amsterdan-dev/tucanuvem-lab-balcao/pull/2) · [51770846450](https://github.com/amsterdan-dev/tucanuvem-lab-balcao/actions/runs/51770846450) | `Build e testes` falhou exatamente nas 2 asserções (`CanReserveChecksStateAndQuantity(True, 1, 1, True)` e `OnlyAnActiveProductWithEnoughStockCanBeReserved`; 5 passaram / 2 falharam / 7 total); `Qualidade final` falhou e `gh pr merge 2 --squash` foi bloqueado pelo ruleset |
| 3 · Correção + título inválido + evento `edited` | [51771053773](https://github.com/amsterdan-dev/tucanuvem-lab-balcao/actions/runs/51771053773) (bloqueado) e [51771155060](https://github.com/amsterdan-dev/tucanuvem-lab-balcao/actions/runs/51771155060) (liberado) | Com `quantity <= Available` e título `ajuste estoque`, `Build e testes` passou mas `Verificar titulo do PR` e `Qualidade final` falharam e bloquearam o merge; ao editar o título para `feat(catalogo): permitir a reserva da última unidade`, `edited` re-disparou o fluxo e os 3 jobs passaram |
| 4 · PR #3 só de documentação | [PR #3](https://github.com/amsterdan-dev/tucanuvem-lab-balcao/pull/3) · [51771352709](https://github.com/amsterdan-dev/tucanuvem-lab-balcao/actions/runs/51771352709) · squash `048efc5` | Alteração restrita a `docs/glossario.md` concluiu os 3 jobs em poucos segundos sem checks pendentes e entrou por squash na `main` |
| 5 · Branch atualizada (`strict`), squash, tag e clone limpo | [51771451293](https://github.com/amsterdan-dev/tucanuvem-lab-balcao/actions/runs/51771451293) · squash `bfdc243` · tag `balcao-ed1-cap-03` | Após o PR #3 avançar a `main`, o merge do PR #2 foi recusado por `strict_required_status_checks_policy`; após atualizar `feat/limite-de-estoque`, os 3 checks passaram, o squash entrou em `bfdc243` com diff vazio frente à branch, os 7 testes passaram na `main` e em um clone limpo do GitHub com `checkout balcao-ed1-cap-03` |

**Limitações registradas.** A prova hospedada validou o perfil **estudo individual** (`required_approving_review_count: 0`). O perfil **equipe** (aprovação independente por uma segunda conta revisora e code owners para workflows/regras) ainda não foi exercitado no servidor. As regras das branches `main` oficiais de `tucanuvem` e `tucanuvem-library` continuam separadas desta skill didática.

## Evidência da segunda amostra · Balcão 14–15 (25/12/2026)

Executada em cópia descartável fora de `books/`, partindo de `balcao-retomada-14.tar.gz` e do anexo `eshop-capitulo-15.tar.gz`, com PostgreSQL `18.7-alpine`, Mailpit `v1.29.1`, migrations EF Core e `Shop.Api` reais em Docker Compose isolado (`piloto-balcao-14-15`, desmontado ao final com `down -v --rmi local`). Nenhuma alteração foi feita em `books/csharp/eshop-on-web/`.

| Cenário ensaiado | `Shop.Tests` (domínio/aplicação) | Prova real no PostgreSQL 18.7 + HTTP | Decisão de revisão demonstrada |
| --- | --- | --- | --- |
| Cap. 14 · Defeito A (`x.Available > quantity` em `CatalogStock.cs`) | **11/11 aprovados** (33 ms) | Disputa simultânea de Ana e Bruno por 1 unidade devolveu **`[409, 409]`** com `saldo_restante=1` | **Recusar o PR mesmo com todos os testes unitários verdes:** `CanReserve(1)` no domínio passa, mas a última unidade fica invendável no banco |
| Cap. 14 · Defeito B (`return true;` em `CatalogStock.Reserve`) | **11/11 aprovados** (32 ms) | Disputa simultânea por 1 unidade devolveu **`[200, 200]`** (dois pedidos aceitos para uma única peça) | **Recusar o PR mesmo com todos os testes unitários verdes:** sem checar `affected == 1`, a API aceita venda dupla |
| Cap. 14 · Correção (`x.Available >= quantity` e `affected == 1`) | **11/11 aprovados** (46 ms) | Disputa concorrente devolveu **`[200, 409]`** com `saldo_A=0` e 0 pedidos para o perdedor; falha no 2º item devolveu `409`, preservou `saldo_B=1` (rollback) e manteve o carrinho intacto | Sustenta o ADR da aula 14 (reservar no checkout na mesma transação do pedido) com evidência observável |
| Cap. 15 · Idempotência, conflito e concorrência | **11/11 aprovados** (54 ms) | Tentativa 1 criou pedido (`200`, saldo `0`); repetição idêntica devolveu `200` com o mesmo `order_id` sem nova baixa; `GET /api/orders/attempts/{id}` devolveu `200` para Ana e `404` para Bruno; mesma chave com endereço alterado devolveu **`409`** preservando o pedido; duas compras concorrentes com chaves distintas em outro item com saldo 1 devolveram **`[200, 409]`** | Distingue repetição legítima após resposta perdida, conflito de payload, isolamento de conta e disputa entre compradores distintos |

**Nota de adoção editorial.** Os ensaios das amostras 01–03 e 14–15 validaram o custo e a eficácia didática fora de `books/`. Alterar a edição publicada do Balcão continua sendo uma decisão editorial separada — quando aprovada, exigirá a reconstrução independente completa da obra em duas rodadas de três agentes.
