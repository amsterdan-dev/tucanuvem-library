# Auditoria da Margem · 18 de dezembro de 2026

[Plano e andamento](plano.md) · [Provas e exemplos dos 20 livros](livros-2026-12-18.md) · [Inventário ilustrado](../titulos-e-capas.md)

**Etapa 1 concluída localmente.** Um agente que recebe apenas os repositórios já consegue descobrir a fila, a didática, a identidade visual e as receitas de validação. Os maiores riscos ao retomar o trabalho estão nas instruções divergentes para cadastrar um livro, nas exceções ao ambiente Docker e na passagem da capa do acervo para a interface. A primeira entrega de skills também exige uma decisão sobre os filtros de publicação.

O próximo trabalho da metodologia é o manual editorial. O próximo título da fila é **Cofre**, volume 13. São decisões separadas. Não houve início de livro, mudança de conteúdo ou publicação nesta auditoria.

## O que foi examinado

| Repositório e revisão local | Escopo |
| --- | --- |
| [margem-library · 9d3a5af](https://github.com/caranguejo-mg/tucanuvem-library/tree/9d3a5af66e856546ab5997d0cbce2adc510b0286) | Guias, 20 livros, 20 projetos, capas, anexos, scripts de validação e workflow. |
| [books · 92e4535](https://github.com/caranguejo-mg/tucanuvem/tree/92e4535f02f8b7601c320f85e612787b0a7966cc) | Manuais, registros de design, catálogo, filtros, acesso, leitor, interação com as capas, testes e publicação. |
| [books · 82fb87d](https://github.com/caranguejo-mg/tucanuvem/tree/82fb87d82c4b4450b60b6da6f6c02d2edb3a184f) | Revisão do leitor fixada em [acervo.yml](../../.github/workflows/acervo.yml). Validada separadamente com o mesmo conteúdo. |
| `margem-arquivo` · `36e6780` | [Regras de guarda](https://github.com/caranguejo-mg/margem-arquivo/blob/main/README.md), metadados, inventário e comparação de objetos Git. As obras ficaram isoladas do leitor. |

A verificação estrutural abrange todas as páginas e todos os projetos. A análise pedagógica usa as aberturas, a progressão dos sumários, exemplos intermediários, encerramentos e guias técnicos. A [tabela por obra](livros-2026-12-18.md) permite conferir a escolha de uma aula por livro. Esta etapa não inclui revisão frase por frase, checagem externa de cada fonte, leitura-piloto humana, certificação jurídica ou execução integral das vinte suítes funcionais.

## Prioridades para as próximas etapas

### 1. Corrigir o exemplo de cadastro antes de transformá-lo em modelo

O [README do acervo](../../README.md#adicionar-um-livro) começa com `draft`, nome de projeto e criação da pasta intermediária. O [manual de livros do leitor](https://github.com/caranguejo-mg/tucanuvem/blob/92e4535f02f8b7601c320f85e612787b0a7966cc/docs/livros.md#criar-os-três-arquivos-mínimos) recomenda rascunho no início, mas seu exemplo já marca `public`, omite `project` e usa `mkdir` sob `books/go`. A árvore atual só tem `books/csharp`.

**Ensaio.** Numa pasta temporária sem a categoria Go, o primeiro `mkdir` falhou. Com a pasta corrigida e Pauta como controle, o indexador atual listou duas obras com o JSON do leitor, uma delas sem projeto. Com o JSON do acervo, listou somente Pauta. Um catálogo contendo apenas o rascunho foi recusado por estar vazio. A escolha de manter um livro autorizado na prévia permite testar a exclusão sem confundir os dois efeitos.

**Etapas 2 e 7.** Usar o exemplo do acervo como referência. Separar a receita de cadastro real da prévia descartável. Demonstrar no teste que um rascunho não entrega capítulos nem recursos. Distinguir o mínimo aceito pelo indexador dos requisitos editoriais de uma obra de programação.

### 2. Decidir como as skills entram no Git sem surpreender quem publica

Os três repositórios não tinham `SKILL.md` versionado nas revisões examinadas. Há instruções em Markdown, ferramentas executáveis e registros do Impeccable. A disponibilidade de uma skill instalada no computador não acompanha um clone.

**Ensaio.** Em um Git descartável, cada mudança abaixo foi comparada com o commit imediatamente anterior pelo [filtro do acervo](../../.github/precisa-publicar.sh) e por [needsDeployment do leitor](https://github.com/caranguejo-mg/tucanuvem/blob/92e4535f02f8b7601c320f85e612787b0a7966cc/scripts/production.mjs). A tabela indica elegibilidade quando essa é a única diferença. Nenhum workflow foi disparado.

| Caminho de teste | Acervo elegível para R2 | Leitor elegível para deploy |
| --- | --- | --- |
| `docs/metodologia/plano.md` | Não | Não |
| `EDITORIAL.md` | Não | Não |
| `.agents/skills/margem-writing/SKILL.md` | Sim | Sim |
| `.agents/skills/margem-writing/scripts/verificar.sh` | Sim | Sim |

**Antes do envio das etapas 4 e 5.** Decidir quais arquivos contam como documentação. Testar Markdown isolado, auxiliares executáveis, conteúdo misto, exclusões e renomeações. Manter as verificações de código para scripts. O filtro do site compara com a produção ativa, portanto um deploy anterior pendente também pode mudar o resultado.

### 3. Explicitar o que cada percurso exige do estudante

Os 20 projetos incluem `m` executável. Em 16 livros, o primeiro capítulo já mostra um comando Docker antes de uma linha iniciada por `./m`, além de mencionar ajuda e shell. Essa observação não prova a ordem de cada operação posterior. Pátio e Travessa ensinam uma versão em `caderno/m` e distribuem o utilitário final no pacote. Os [percursos do Pátio](../../books/csharp/patio/pt-br/Sum%C3%A1rio.md) e os [da Travessa](../../books/csharp/travessa/pt-br/Sum%C3%A1rio.md) distinguem a bancada de software das práticas em VPS e máquinas virtuais.

**Balcão e Encontros exigem atenção.** Os dois projetos privados têm o atalho, mas as aulas públicas não ensinam `./m`. A [auditoria dos estudos](../auditoria-estudos.md#resultados-da-revisão-local) registra utilitários do host, inclusive Python e Make em Encontros. Abrir o README da solução privada não resolve a experiência de quem só acessa a biblioteca.

**Etapas 2, 3 e 7.** Declarar os pré-requisitos por percurso. Manter o padrão de ensinar o comando completo, explicar o efeito e construir o atalho com CLI livre. Registrar os dois estudos para revisão própria. Para demonstrar autonomia do leitor, começar em pasta vazia usando somente as aulas e os anexos distribuídos.

### 4. Definir a autoria que deve aparecer nos cartões

O [guia didático](../didatica.md) pede registro de autoria. O [indexador](https://github.com/caranguejo-mg/tucanuvem/blob/92e4535f02f8b7601c320f85e612787b0a7966cc/src/library/catalog.server.ts#L96-L105) lê a linha de autoria do sumário. O catálogo local devolveu `authors` vazio nos 20 livros. A ficha fictícia de controle preencheu o campo. A busca por autor está implementada, mas não tem dados de autoria nessas vinte fichas.

**Etapa 2.** Definir com o autor a assinatura pública desejada e onde manter créditos da obra, software de origem, figuras e anexos. Não inferir autoria do livro pelo titular do repositório ou pelo criador do software estudado. Balcão e Encontros já têm seções de créditos nos sumários. O campo vazio no cartão não demonstra ausência de créditos no texto.

### 5. Unir as duas partes da entrega visual

O [registro de capas](../capas/colecao.json) associa pasta, título, projeto, situação, espécie e paleta. A busca, o assunto, a cor da paisagem e o movimento dependem também de arquivos do leitor. O vínculo é o nome do projeto com acentos. As vinte associações conferem hoje.

| Dado | Referência e teste |
| --- | --- |
| Arte do livro | [Guia de capas](../capas/README.md), [cenas e instruções](../capas/ilustracoes.md) e `pt-br/imagens/capa.webp`. O WebP da edição fornece a amostra de fundo. Os recortes históricos não substituem a capa. |
| Espécie e cor da interface | [fauna.ts](https://github.com/caranguejo-mg/tucanuvem/blob/92e4535f02f8b7601c320f85e612787b0a7966cc/src/components/fauna.ts). Em Circula, a amostra é `#5EF9CE` e a tinta da interface é `#21c8a0`. A comparação deve preservar a relação visual, sem exigir igualdade de hexadecimais. |
| Assuntos | [categories.ts](https://github.com/caranguejo-mg/tucanuvem/blob/92e4535f02f8b7601c320f85e612787b0a7966cc/src/library/categories.ts). Pátio e Travessa estão fisicamente em `csharp` e aparecem no filtro Infraestrutura. |
| Movimento | [Cena por projeto](https://github.com/caranguejo-mg/tucanuvem/blob/92e4535f02f8b7601c320f85e612787b0a7966cc/src/components/paper-scene.tsx), [animações](https://github.com/caranguejo-mg/tucanuvem/blob/92e4535f02f8b7601c320f85e612787b0a7966cc/src/styles/paper-animals.css) e [gestos documentados](https://github.com/caranguejo-mg/tucanuvem/blob/92e4535f02f8b7601c320f85e612787b0a7966cc/DESIGN.md#gestos-das-capas). |

**Risco observado.** Uma chave de projeto fictícia recebe espécie vazia, cor genérica e a coleção de origem. O [teste de cenas](https://github.com/caranguejo-mg/tucanuvem/blob/92e4535f02f8b7601c320f85e612787b0a7966cc/tests/library.test.mjs#L169-L207) admite um projeto sem cena. O [conferidor de capas](../capas/compor.cjs) verifica a coincidência do título com o sumário, mas não reserva títulos repetidos como faz para projetos e animais. O workflow do acervo não chama esse conferidor. Tanto a seleção de projetos quanto o inventário de capas partem de `books/csharp`.

**Etapas 4, 5 e 7.** A entrega de um novo animal precisa incluir registro, tema, gesto e busca. Distinguir compatibilidade com fichas antigas de cobertura obrigatória dos projetos ilustrados. Ensaiar o caso de um nome ausente e de dois títulos iguais. Ao abrir outra coleção, rever a descoberta por pasta. A revisão visual continua necessária para espécies parecidas, anatomia, legibilidade em miniatura e semelhança perceptiva de fundos.

## Decisões que um agente precisa recuperar

A tabela separa o que já está registrado das decisões e procedimentos que ainda dependem de contexto. As recomendações desta auditoria ficam para as etapas indicadas.

| Assunto | O que já se recupera pelos arquivos | Lacuna ou ponto de atenção |
| --- | --- | --- |
| Aprovação e entrega | [Ciclo de cada livro](../../AGENTS.md#ciclo-de-cada-livro). Propor um volume, aguardar o aceite, produzir e validar localmente, publicar e conferir quando autorizado. Um pedido de manter local continua valendo até liberação. | O ciclo está documentado. Falta um registro único por trabalho em curso com a última prova, os arquivos ainda locais e o alcance do pedido. Uma aprovação de livro não autoriza um deploy independente do site. Etapa 6. |
| Fila | [Coleção .NET](../colecao-dotnet.md). Circula introduz a série. Os onze volumes de Pauta a Ingressos precedem Virada. Os dois estudos, os três fundamentos e os dois laboratórios ficam fora dessa numeração. | A abertura da segunda fase ainda apresenta todos os itens como planejados, embora Virada já tenha registro de publicação. Marcar o estado por volume e distinguir a posição na fila do aceite para começar. Etapa 6. |
| Profundidade | [Didática](../didatica.md). Partir do problema, prever, construir, medir, quebrar, corrigir e transferir. Há um percurso específico para capítulos conceituais. | Faltam critérios aplicados a pares de exemplos para calibrar a voz em português, a quantidade de ajuda e uma resposta suficientemente fundamentada. Usar Tarifa, Expedição e Sonda como primeiros casos. Etapas 2 e 3. |
| Pesquisa | A didática pede fontes oficiais e trabalhos reconhecidos, versões, datas e limites. [Circula 18](../../books/csharp/circula/pt-br/18%20-%20Guia%20de%20estudo%20e%20referencias.md) mostra como explicar o uso das referências. | A data bibliográfica não informa quando uma afirmação foi verificada. Definir como localizar a fonte da decisão, a versão testada e o motivo para revisar a aula após uma mudança. Etapas 2 e 4. |
| Nomes e endereços | [Guia de títulos](../titulos-e-capas.md). O assunto pesquisável fica no título e a cena no nome do projeto. Em Balcão e Encontros o título visível já difere de `book.json.name` para preservar endereços. | Transformar os dois casos em teste de preservação de URL. Uma rotina que igualasse todos os nomes alteraria os links distribuídos. Etapas 3 e 7. |
| Estante e leitura | [Produto](https://github.com/caranguejo-mg/tucanuvem/blob/main/PRODUCT.md), [design](https://github.com/caranguejo-mg/tucanuvem/blob/main/DESIGN.md) e [registro do Impeccable](https://github.com/caranguejo-mg/tucanuvem/tree/main/.impeccable). Salvos é exclusivo, cada capítulo é contínuo, o índice fica à esquerda, o mapa troca de capítulo e Voltar recupera a estante. A capa abre na estante e fica estática na leitura. | O procedimento de capa no acervo termina antes de designar o novo gesto e os assuntos no leitor. Registrar o trabalho coordenado nos dois clones, inclusive estado inicial antes da hidratação, recarga, retorno e interrupção da animação. Etapas 4 e 5. |
| Privacidade | [Biblioteca pública](../../README.md#biblioteca-pública). Originais, projetos de referência e armazenamento continuam privados. A pasta de idioma inclui até recursos aceitos sem links. | O [teste antigo de MyMeetings](../../AGENTS.md#8-teste-reversível-do-mymeetings) é histórico e ainda aparece nos atalhos do README. Identificá-lo como tal na entrada. Usar a [entrega pública](../../AGENTS.md#7-entrega-e-evidências) nas instruções correntes. Etapa 6. |

### O que ainda exigiria a conversa anterior

A ordem das **nove etapas da metodologia**, o conjunto proposto de **skills** e a exigência de **testá-las com agentes sem histórico** não constavam como programa de trabalho nos arquivos da revisão inicial. O [plano](plano.md) preserva essas decisões. Também faltava um mecanismo compartilhado para registrar uma pausa, a restrição de publicar e o próximo teste a executar. A etapa 6 precisa resolver esse caso tanto ao trocar de conta no mesmo computador quanto ao retomar em outro clone. Uma anotação não transporta alterações locais.

Os arquivos já preservam as preferências sobre profundidade, comandos longos antes de atalhos, animais inéditos, temas claro e escuro e movimento durante a leitura. Vale evitar a criação de cópias concorrentes dessas regras. A visualização do [painel](../capas/colecao.webp) dá três referências úteis de composição. A fruta do tucano cria expectativa, a gota sob a onça mostra a consequência e a bolha do polvo orienta o olhar. Os três gestos funcionam mesmo com o título oculto. O painel não substitui revisão anatômica de cada original em tamanho real.

## Evidências locais

### Catálogo e leitor

Usamos cópias dos arquivos versionados, Node 26.13.1, npm 11.20.0 e o mesmo diretório de conteúdo nas duas revisões. A instalação foi feita com pacotes em cache. O primeiro ensaio teve bloqueio de subprocessos do ambiente. As duas execuções abaixo terminaram após permitir o servidor local de teste e o Git descartável. `TEST_R2` ficou desativado.

| Revisão | Verificação de tipos e build | Testes aprovados | Edições | Páginas | Referências internas verificadas | Imagens e anexos |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| Fixa do acervo, `82fb87d` | Passou | 11 de 11 | 20 | 326 | 804 | 75 |
| Atual do leitor, `92e4535` | Passou | 14 de 14 | 20 | 326 | 1.110 | 75 |

As contagens pertencem a versões diferentes do [teste de navegação](https://github.com/caranguejo-mg/tucanuvem/blob/92e4535f02f8b7601c320f85e612787b0a7966cc/tests/library.test.mjs#L243-L284). O teste atual também percorre referências no cabeçalho da leitura. O conteúdo permaneceu igual. A diferença entre as revisões não implica, por si só, atualizar `READER_REVISION`.

- **Catálogo.** Os 20 sumários dão acesso aos 306 textos das respectivas edições. Os 401 caminhos do catálogo ficam em `csharp/<pasta>/pt-br/`. São 326 páginas, 37 imagens e 38 pacotes. As 20 fichas têm `access: public`. Os testes de acesso também usam casos fictícios de rascunho e falta de autorização.
- **Anexos.** A inspeção dos índices dos 38 pacotes encontrou 617 entradas de arquivo regular. Não apareceram caminhos absolutos, componentes `..`, links, entradas especiais ou componentes chamados `.env` ou `.git`. Esse exame de nomes não certifica o conteúdo dos arquivos.
- **Identidade.** O conferidor rodou em Docker com o acervo somente para leitura. Passaram o registro, as dimensões, a opacidade, as cores, o painel e a tabela. O cruzamento com o catálogo e o leitor encontrou 20 títulos distintos, 20 projetos, 20 espécies, 20 amostras de fundo, 20 cores de interface e 20 componentes de cena distintos. Cada projeto está nos assuntos e na tabela de gestos.
- **Interação.** Chromium local em 1366 × 840 com movimento e 390 × 840 com toque simulado e movimento reduzido. Nos dois tamanhos, a estante exibiu 20 cartões. Testamos persistência do tema claro após recarga, salvar Pauta, trocar Salvos por APIs sem acúmulo, entrar pela lista, fechar o mapa com Escape, confirmar o foco de volta no botão, abrir o primeiro capítulo, voltar à URL de origem e buscar Circula por “tucano”. A pausa e a retomada foram acionadas na tela larga. Nenhum erro de página foi observado e não houve estouro horizontal nas telas verificadas. Permanecem fora da amostra outros navegadores, leitores de tela e avaliação quadro a quadro.
- **Documentação.** Antes desta entrega, o exame de destinos locais e links entre os três repositórios cobriu 13 Markdown de orientação do leitor, 9 do acervo, o README do arquivo e os 20 README principais dos projetos. Foram verificados 652 destinos, com 135 âncoras de seção, sem referência local ausente. A conferência usou arquivos das revisões locais e títulos normalizados. Não houve acesso aos serviços externos.

### Projetos e arquivo privado

- O teste do [seletor](../../.github/testar-selecao.sh) passou. A listagem completa separou 18 projetos na matriz e os dois estudos nos seus grupos próprios. Os 58 arquivos Compose na raiz dos projetos passaram por validação de configuração sem interpolação nem resolução de arquivos de ambiente. O teste de sintaxe e a execução de `./m help` passaram nos 20 projetos. A ajuda foi executada sem rede em Docker, com os diretórios em modo de leitura.
- As provas locais de montagem ou paridade passaram nos [20 projetos](livros-2026-12-18.md). Como amostra funcional executamos também [Radar](../../books/csharp/radar/project/scripts/validar.sh) sem argumento de etapa no SDK .NET 10.0.405 em Docker. Passaram os 15 capítulos, incluindo detecção e reversão de defeitos, regressão de 07 a 15, recuperação das duas escolas e igualdade dos 24 arquivos. Os resultados históricos das outras suítes permanecem em [validação](../validacao.md). Não os contabilizamos como testes desta rodada.
- Repetimos a prova de [ancestralidade e igualdade das árvores importadas](../auditoria-estudos.md#que-versões-estamos-comparando) de eShopOnWeb e MyMeetings nos commits documentados. Os dois pares conferem. Isso preserva a rastreabilidade das adaptações, sem afirmar que a versão atual permaneceu idêntica à origem.
- O arquivo separado tem 23 fichas e 46 sumários. Os 4.079 caminhos de arquivos sob `books/` coincidem em modo, tipo e objeto Git com os mesmos caminhos em `margem-library@d4c8578`. Nenhum desses caminhos coincide com os do acervo atual. Não há workflow versionado no arquivo. Nenhuma obra arquivada foi instalada na biblioteca de teste.

### Como repetir as verificações principais

Na raiz de uma cópia descartável de `margem-library`, com o leitor ao lado, compare as revisões antes de interpretar os resultados. Para reproduzir os dois leitores, use uma cópia separada de cada revisão conforme a [seção de validação](../../AGENTS.md#validação-completa). Os comandos abaixo não publicam. O último recria a prova funcional do Radar em Docker com o SDK já disponível localmente.

```bash
git rev-parse HEAD
git -C ../tucanuvem rev-parse HEAD
grep 'READER_REVISION:' .github/workflows/acervo.yml
bash .github/testar-selecao.sh
bash .github/selecionar-livros.sh manual HEAD true
unset TEST_R2 VERCEL R2_ENDPOINT
BIBLIOTECA_DIR="$PWD/books" npm --prefix ../tucanuvem run check
docker run --rm --init --network none --pull=never --user 1000:1000 \
  --read-only --tmpfs /tmp:rw,exec,size=512m --cap-drop ALL \
  --security-opt no-new-privileges -e HOME=/tmp -e DOTNET_PROCESSOR_COUNT=2 \
  -e DOTNET_CLI_TELEMETRY_OPTOUT=1 -e DOTNET_NOLOGO=1 \
  -v "$PWD/books/csharp/radar/project:/work:ro" \
  -v "$PWD/books/csharp/radar/pt-br:/pt-br:ro" -w /work \
  mcr.microsoft.com/dotnet/sdk:10.0.405 bash scripts/validar.sh
```

Para as capas, usar o modo [conferir](../capas/README.md#verificar-uma-edição-sem-gravar-no-acervo). Para repetir a suíte completa de uma obra, seguir a [receita do projeto](../validacao.md#rodar-na-máquina-de-revisão) e observar as dependências de cada percurso. As verificações exploratórias desta rodada foram locais. A incorporação de ensaios permanentes ao repositório é tarefa da etapa 7.

## Critério de saída

A etapa 1 entrega o inventário, as diferenças reproduzíveis, os limites dos testes e os exemplos para revisão. As correções propostas continuam abertas. A primeira tarefa da etapa 2 é definir no manual como separar requisitos para publicar, convenções editoriais e exceções dos livros já existentes. Use a divergência de cadastro e os dois estudos de caso para testar se a orientação funciona.
