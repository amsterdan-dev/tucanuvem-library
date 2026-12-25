# Como ensinar o trabalho em equipe nos projetos da Tucanuvem

**Proposta para a metodologia · 24 de dezembro de 2026**

A API Loja Ágil serve de referência para um piloto no Balcão. Esta etapa cobre somente o planejamento.

## Como retomar em outra máquina

**Objetivo confirmado.** Ensinar a trabalhar em equipe desde o primeiro capítulo. Acompanhar mudanças por commits e pull requests, registrar decisões de arquitetura, documentar o domínio e demonstrar a proteção efetiva da `main`. A ideia de um novo livro baseado na API Loja Ágil foi cancelada. A referência externa serve apenas para estudar o processo de engenharia.

**Proposta em avaliação.** Experimentar o fluxo no Balcão e integrar uma skill especializada às skills editoriais. Avaliar o custo de manter um repositório por projeto depois do piloto. A escolha de um laboratório remoto, o perfil de revisão e a política dos repositórios da biblioteca continuam em aberto.

**Estado da entrega.** Apenas o planejamento foi preparado. A skill, o piloto e as regras remotas ainda não foram implementados. O plano é independente da conversa e de qualquer clone temporário.

1. Localize os clones vizinhos [tucanuvem-library](https://github.com/amsterdan-dev/tucanuvem-library) e [tucanuvem](https://github.com/amsterdan-dev/tucanuvem). Confira as instruções locais, a revisão e as alterações pendentes de cada um. As bases do estudo foram `296c5bc` no acervo e `2503e5b` no leitor.
2. No acervo, consulte [as instruções](../../AGENTS.md), o [manual editorial](../../EDITORIAL.md), a [memória](memoria.md) e as [skills locais](../../.agents/skills/). O livro se chama *Carrinho, estoque e pedidos com ASP.NET Core*. A pasta histórica é `books/csharp/eshop-on-web/`.
3. Comece pelo [piloto do Balcão](#piloto-proposto-no-balcão). A primeira entrega proposta é o ensaio local das aulas 01 a 03 em uma cópia descartável, com a falha, a correção e o ponto de retomada. Reserve os capítulos 14 e 15 para a segunda amostra.

**Mensagem sugerida para abrir a próxima conversa**

> Leia este plano e retome a metodologia de engenharia da Tucanuvem. Confira o estado atual do acervo e do leitor. Explique o que ainda precisa de decisão e detalhe o primeiro ensaio local do Balcão. Mantenha o trabalho em planejamento até eu pedir a implementação. Preserve o catálogo e as regras remotas.

## O que o aluno deverá conseguir fazer

Ana vê a última caneca. Uma mudança de um único sinal na comparação impede a venda. O aluno abre o pull request (PR) da mudança, localiza o teste que falhou, explica a regra, corrige a condição e comprova que a revisão corrigida pode entrar na `main`. Mais tarde, dois clientes tentam comprar a mesma peça. O teste anterior continua passando. Que prova falta para aprovar a mudança?

O aluno deve conseguir acompanhar uma decisão do relato do cliente até o teste, defender o que entra na branch principal, reconstruir uma etapa anterior e investigar uma regressão. No exercício final, deve também saber recusar uma mudança com todos os testes verdes e explicar qual caso importante ficou de fora.

## Decisão proposta

Criar **uma skill local `tucanuvem-engineering` no acervo** para planejar, produzir e verificar o histórico didático de uma obra. Conectar as skills existentes por chamadas breves nos pontos certos. Começar pelo guia e por um exemplo pequeno antes de automatizar.

| Alternativa | Vantagem | Limitação que orienta a decisão |
| --- | --- | --- |
| Ampliar apenas `tucanuvem-project` | Mantém a construção e os comandos em um lugar | O planejamento dos PRs precisa começar antes da implementação. A revisão das decisões e das regras do servidor tem provas próprias |
| Criar uma skill isolada | Pode ser chamada diretamente numa obra existente | Um livro iniciado por `tucanuvem-book` poderia passar por todo o ciclo sem usá-la |
| **Skill especializada integrada ao ciclo** | Permite planejar e auditar a mesma mudança de ponta a ponta | Exige um guia comum, um exemplo real e testes de descoberta para evitar duplicação |

O guia proposto em `docs/metodologia/fluxo-de-engenharia.md` será a referência editorial. O `SKILL.md` curto dirá quando agir, quais entradas ler, quais provas guardar e onde parar. Um validador local confere arquivos e relações. O GitHub aplica as regras da branch. Cada livro ensina a prática com o próprio problema.

### O que já podemos aproveitar

- [Doca, capítulo 4](../../books/csharp/doca/pt-br/04%20-%20Uma%20segunda%20porta%20de%20entrada.md), já pede uma decisão com alternativas e condição de revisão. [Encontros, capítulo 24](../../books/csharp/mymeetings/pt-br/24%20-%20Leve%20as%20verifica%C3%A7%C3%B5es%20para%20a%20CI.md), explica por que um job pulado pode esconder uma falha.
- Na Loja Ágil, estudar o [fluxo de PRs](https://github.com/aluiziodeveloper/api-loja-agil/blob/9e263cba3db199e3f9faad919591ef9e66c02385/docs/adr/0007-pull-request-workflow.md), o [modelo de revisão](https://github.com/aluiziodeveloper/api-loja-agil/blob/9e263cba3db199e3f9faad919591ef9e66c02385/.github/pull_request_template.md) e as [regras declaradas](https://github.com/aluiziodeveloper/api-loja-agil/blob/9e263cba3db199e3f9faad919591ef9e66c02385/.github/ruleset-main.json). Produzir exemplos e configurações próprios. O [manifesto](https://github.com/aluiziodeveloper/api-loja-agil/blob/9e263cba3db199e3f9faad919591ef9e66c02385/package.json) declara `UNLICENSED`.

## Onde o histórico vai morar

| Lugar | Função proposta |
| --- | --- |
| Acervo, em `books/<categoria>/<livro>/` | Preservar as páginas, anexos, licenças e `project/` de referência. Guardar o mapa de etapas e a relação com o código ensinado. Sem repositório Git aninhado |
| Pasta de trabalho do aluno | Construir a partir das páginas. Executar os testes com Docker. Oferecer Git em contêiner para quem quiser reproduzir os commits sem instalar Git na máquina |
| Repositório de laboratório no GitHub | Em uma raiz própria, ensaiar Actions, PRs e proteção real. Começar com um único piloto descartável autorizado. O aluno pode repetir em um repositório sob seu controle |
| Repositório didático público, se aprovado depois | Para uma obra que justifique manutenção contínua, publicar apenas o material liberado, com PRs e tags navegáveis. Vincular cada marco à edição e comparar com a reconstrução do livro |

Manter o [percurso principal](../didatica.md#projetos-executáveis) acessível com editor, Bash e Docker. Quem não usa GitHub acompanha o diff, escreve a justificativa de revisão, executa a prova e recupera a etapa. A prática hospedada permite observar o que o servidor realmente recusa. Nenhum exercício exige permissão no acervo, conta paga ou exposição do trabalho do aluno.

Os workflows em `project/.github/workflows/` são arquivos do exemplo. O [GitHub Actions procura workflows na raiz do repositório](https://docs.github.com/en/actions/reference/workflows-and-actions/workflow-syntax). Em um laboratório separado, a pasta construída pelo estudante vira a raiz. Copiar só os arquivos revisados, preservar avisos, omitir credenciais, dados reais, originais em rascunho e histórico dos clones. Evitar duas cópias editadas em paralelo. A referência de cada etapa é o estado reconstruído das páginas e dos anexos autorizados.

## Como uma mudança atravessa o livro

1. **Começar pelo incidente.** Registrar quem foi afetado, a regra do negócio, um exemplo aceito e um recusado. Dar nomes estáveis aos termos no glossário. Desenhar um mapa de contextos quando duas áreas precisarem se entender. Registrar os erros observáveis quando houver contrato de API.
2. **Abrir uma branch curta.** Desde a primeira aula prática, mostrar a base, o objetivo e o que fica fora da mudança. Explicar o diff antes de adicionar arquivos. Mostrar a forma completa de cada comando antes de propor atalhos.
3. **Produzir evidência.** Escrever um teste que detecte o defeito, observar a falha certa, implementar e repetir. Um registro de decisão arquitetural (ADR) cabe quando há alternativas com custos relevantes. Registrar contexto, escolha, consequência, prova e quando rever. Ao substituir a escolha, ligar a decisão nova à anterior.
4. **Guardar o avanço.** Fazer commits pequenos com intenção legível, seguindo [Conventional Commits](https://www.conventionalcommits.org/en/v1.0.0/). Cada etapa executável precisa de uma forma de retomada. Uma aula conceitual pode produzir apenas uma decisão ou revisão.
5. **Revisar um conjunto coerente.** Abrir um PR por mudança que possa ser avaliada e revertida em conjunto. Agrupar capítulos compatíveis e separar riscos independentes. Incluir problema, escopo, alternativas, teste antes e depois, risco, recuperação e pergunta ao revisor. Um teste falho faz parte do aprendizado na branch. Integrar só após a correção.
6. **Integrar e conferir.** Comparar os arquivos da revisão final com o resultado do squash, repetir as provas no commit integrado e marcar esse commit com uma tag de edição e etapa. Reverter por outro PR. Não mover tags publicadas.

**Como retomar depois do squash.** O squash cria um commit na `main`. Se o PR reunir três capítulos, o último estado integrado recebe a tag de entrega. Para os intermediários, preservar a montagem por capítulo e o mapa de arquivos. Se a edição prometer checkout individual, manter tags próprias nos commits intermediários revisados antes de remover a branch, testar a recuperação em clone novo e distingui-las das tags da `main`. Nunca depender do SHA alheio para reconstruir o exercício.

No mapa do projeto, cada linha relaciona capítulo, estado de partida, regra, mudança, prova, defeito, recuperação e marco. Acrescentar PR, SHA testado, execução e SHA integrado quando existirem. Falha induzida, revisão simulada, revisão de agente e aprovação humana devem ser identificadas separadamente.

## Como proteger a main no laboratório

A proteção deve valer para código, documentação, dependências, workflows e reversões. Um arquivo JSON permite repetir a configuração. A aplicação depende de [criar ou importar o conjunto de regras e ativá-lo no servidor](https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-rulesets/creating-rulesets-for-a-repository). Verificar antes se o plano da conta e a visibilidade escolhida permitem esses recursos. Há [suporte em repositórios públicos no GitHub Free](https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-rulesets/available-rules-for-rulesets). Manter a privacidade escolhida pelo aluno.

### Ordem de ativação proposta

1. **Base.** Em um novo laboratório autorizado, criar `main` com um commit vazio. Ativar a exigência de PR antes de incorporar código. Bloquear exclusão e push forçado, exigir resolução das conversas, permitir apenas squash e manter a lista de exceções vazia. Conferir se o método de merge também está habilitado no repositório.
2. **Primeiro PR.** Incluir modelo de PR, regras propostas, workflow mínimo e primeira prova executável. Usar `pull_request` para `main`, permissões de leitura, ações fixadas por SHA e dados fictícios. Manter publicação e credenciais de produção fora desse fluxo.
3. **Checks obrigatórios.** Executar primeiro os jobs e observar seus nomes, origem e sucesso recente. Antes do primeiro merge, exigir título do PR e uma verificação final de qualidade, com a branch atualizada. Reagir também à edição do título. O check final deve aguardar as dependências, rodar mesmo em caso de falha e rejeitar falha, cancelamento ou ausência de prova obrigatória. Exercitar um PR só de documentação. Os [checks obrigatórios](https://docs.github.com/en/pull-requests/how-tos/merge-and-close-pull-requests/troubleshooting-required-status-checks) precisam ter passado no repositório nos últimos sete dias para a configuração. Filtros no workflow podem deixar verificações pendentes. Um job pulado pode ser aceito.
4. **Progressão.** Começar com compilação e teste disponíveis. Acrescentar integração, contrato, arquitetura e navegador conforme cada promessa entrar no livro. Antes de exigir um check novo, provar que executa e que a versão defeituosa falha. Reservar testes caros de mutação para o tema e a frequência que justifiquem o custo.
5. **Verificação.** Comparar as [regras efetivas da branch](https://docs.github.com/en/rest/repos/rules#get-rules-for-a-branch) com a configuração pretendida e consultar as exceções no ruleset. Manter evidências por SHA e verificar novamente após mudanças de nome, origem ou dependências dos jobs.

| Perfil | Como permitir o merge |
| --- | --- |
| Estudo individual | PR, resolução de conversas e checks obrigatórios. Zero aprovações humanas exigidas. A pessoa descreve sua própria revisão |
| Equipe com revisor elegível | Todas as regras anteriores e pelo menos uma aprovação independente. Invalidar aprovações após alterações relevantes. Prever revisão de responsáveis para workflows e regras, inclusive no primeiro PR |

### Testes de aceitação no servidor

Somente em laboratório descartável autorizado, sem vínculo com produção. Usar uma conta com permissão de escrita que consiga enviar uma branch de trabalho. Registrar a revisão da base, a regra observada e o resultado.

| Ensaio | O que comprova a aceitação |
| --- | --- |
| Tentar um push comum diretamente na `main` | A regra de PR recusa a atualização e o SHA da base permanece igual. Uma falha de autenticação invalida a prova |
| Apresentar um PR pronto para revisão com a comparação incorreta | A asserção da última unidade falha e o GitHub aponta o check obrigatório como impedimento. Um PR em rascunho seria um controle ruim |
| Corrigir a comparação no mesmo PR | O novo SHA passa. O título inválido ou uma conversa pendente ainda impede a integração quando a respectiva regra se aplica |
| Alterar apenas o glossário | O fluxo termina com sucesso sem deixar checks pendentes. Uma falha real de compilação em outro PR continua bloqueando |
| Integrar e recuperar | Após satisfazer as regras, o squash entra. O teste volta a passar na revisão integrada e o estado marcado é recuperável em outro diretório |

Não é preciso tentar excluir a branch nem forçar atualizações para conferir as regras. Sem ensaio hospedado, registrar **proteção remota não verificada**.

## Piloto proposto no Balcão

Usar primeiro uma cópia descartável das páginas e dos recursos da [edição publicada](../../books/csharp/eshop-on-web/pt-br/Sum%C3%A1rio.md). Há diferenças entre a solução final e os estados das aulas. Aplicar o [roteiro de reconstrução dos estudos de caso](../validacao.md#alterar-um-dos-dois-estudos-de-caso). Preservar o nome da pasta, a ficha histórica, as URLs e os avisos MIT.

| Etapa | O que o aluno entrega | Pergunta que decide a revisão |
| --- | --- | --- |
| 01–02, preparação | Base, exclusões, primeiro commit e PR de fundação com uma prova de compilação | Quem rejeita uma mudança direta na branch principal e como conferir? |
| [03, primeira regra](../../books/csharp/eshop-on-web/pt-br/03%20-%20Catalogo%20em%20memoria.md) | Glossário de saldo e reserva, tabela de limites e um PR com falha e correção | Uma unidade disponível aceita uma e recusa duas? |
| [14, reserva atômica](../../books/csharp/eshop-on-web/pt-br/14%20-%20Checkout%20e%20reserva%20atomica.md) | Mapa de catálogo e pedidos, ADR sobre o instante da reserva e teste concorrente no PostgreSQL | Com dois compradores e uma caneca, o banco guarda um pedido e saldo zero? |
| [15, resposta perdida](../../books/csharp/eshop-on-web/pt-br/15%20-%20Recuperacao%20da%20tentativa.md) | PR com a decisão sobre a chave da tentativa, contrato de conflito e prova de repetição | A mesma tentativa recupera o pedido sem nova baixa? E se o endereço mudar com a mesma chave? |

**Primeira amostra.** Limitar a prototipação inicial aos capítulos 01–03. Na branch `feat/limite-de-estoque`, apresentar o PR `feat(catalogo): permitir a reserva da última unidade`. Usar o teste do capítulo 3. Com a condição `quantity < Available`, uma unidade pedida para uma disponível é recusada. Com `quantity <= Available`, vender a última volta a ser permitido. A regra continua recusando o pedido de duas unidades. O teste deve passar com as duas verificações. Mostrar o diff e registrar a asserção e o resultado de cada revisão.

**Exemplo de decisão a construir na aula 14**

| Campo do ADR | Registro proposto |
| --- | --- |
| Contexto | Ana e Bruno veem uma caneca disponível. O carrinho pode ser abandonado |
| Alternativas | Separar a unidade ao adicionar ao carrinho ou ao aceitar o pedido |
| Escolha | Reservar no checkout, na mesma transação que cria o pedido |
| Custo | A vitrine pode ter mostrado uma unidade que outro cliente já comprou. O comprador precisa receber uma explicação e poder rever o carrinho |
| Prova | Duas tentativas distintas disputam uma unidade. Apenas uma resulta em pedido e o saldo termina em zero |
| Quando rever | A loja passa a prometer uma reserva com prazo já na entrada no carrinho |

**Segunda amostra.** Reconstruir a sequência até o capítulo 15 pelos passos existentes. O método `CanReserve` consultado no capítulo 3 e a escrita condicionada no PostgreSQL do capítulo 14 têm provas diferentes. Pedir ao estudante que avalie um PR cujo teste de domínio passa mesmo com o predicado incorreto no banco. Ele deverá incluir a prova que falta e justificar em que momento o saldo muda. No capítulo seguinte, distinguir duas compras concorrentes de uma tentativa repetida. A transferência final pode usar a última vaga de uma oficina, sem entregar a solução.

## Como incorporar a prática à metodologia

| Ponto de integração no acervo | Mudança futura |
| --- | --- |
| [`tucanuvem-book`](../../.agents/skills/tucanuvem-book/SKILL.md) e [`tucanuvem-plan`](../../.agents/skills/tucanuvem-plan/SKILL.md) | Acionar a nova skill ao criar ou revisar o percurso de um projeto. Planejar responsabilidades, decisões e limites dos PRs no mapa de provas |
| [`tucanuvem-writing`](../../.agents/skills/tucanuvem-writing/SKILL.md) | Mostrar uma revisão guiada, retirar as pistas aos poucos e pedir ao aluno uma decisão final. Explicar vocabulário e comandos na primeira ocorrência |
| [`tucanuvem-project`](../../.agents/skills/tucanuvem-project/SKILL.md) | Recuperar estados, conferir diffs, comparar o código com os testes e reproduzir os checks em Docker |
| [`tucanuvem-review`](../../.agents/skills/tucanuvem-review/SKILL.md) e [`tucanuvem-audit`](../../.agents/skills/tucanuvem-audit/SKILL.md) | Conferir se a decisão é defensável, se a prova distingue o defeito e se a montagem funciona sem acesso ao GitHub. Separar a evidência do servidor |
| [Manual](../../EDITORIAL.md), [instruções](../../AGENTS.md) e [validador](../../.github/editorial.mjs) | Ligar o guia, cadastrar a skill na lista explícita e conferir links e coerência do mapa apenas nas obras adotantes. Provar que uma referência ausente é detectada e que a correção passa |

### Ordem de trabalho e critérios para avançar

1. **Planejamento, etapa atual.** Registrar a proposta e separar o laboratório da operação. Nenhuma alteração na experiência do leitor.
2. **Protótipo local.** Montar a primeira amostra fora de `books/`. Guardar um diff revisável, a falha, a recuperação e a retomada sem conta. Só então consolidar o guia, a skill e os modelos de PR, ADR, glossário e regras. Testar se um agente sem histórico encontra a prática e evita aplicá-la a uma correção de capa.
3. **Prova hospedada.** Com autorização específica para o repositório de teste, aplicar e verificar as regras. Registrar os bloqueios e o merge. Uma simulação local deixa esta etapa pendente.
4. **Piloto editorial.** Fazer a segunda amostra e avaliar o custo para um iniciante. Se o percurso da edição mudar, cumprir a [reconstrução independente](montagem.md#regra-permanente-de-reconstrução) da obra inteira em duas rodadas de três estudantes, validar o projeto e conferir o leitor. Registrar separadamente a entrega autorizada.
5. **Adoção gradual.** Priorizar novos projetos e revisões substantivas. Levar o exercício de política de CI a Encontros e o de decisões a Doca conforme o escopo dessas obras. Respeitar o ritmo de cada livro. Evitar migração em lote dos 35 projetos e exigência de ADR para alterações triviais.

### Limite operacional

A política de trabalho dos mantenedores merece uma decisão separada. Na revisão local do acervo `296c5bc`, [a validação completa](../../.github/workflows/acervo.yml) é manual e [a entrega](../../.github/workflows/entregar.yml) reage a mudanças em `books/**` na `main`. No leitor `2503e5b`, [a validação de PR](https://github.com/amsterdan-dev/tucanuvem/blob/2503e5be401d2e05f8be55e1b53d047c68ed02de/.github/workflows/validar-tucanuvem.yml) filtra caminhos. Este diagnóstico usa os arquivos locais e não atesta as configurações ativas no GitHub.

Antes de propor regras para essas duas branches, levantar proteções existentes, testar um check de PR independente de publicação em todos os caminhos e revisar o procedimento de integração e recuperação. Manter entrega, revisão de credenciais e administração de regras fora da skill didática. O registro deste plano no GitHub cobre a documentação. Criar repositórios, alterar regras remotas e publicar edições são decisões separadas.
