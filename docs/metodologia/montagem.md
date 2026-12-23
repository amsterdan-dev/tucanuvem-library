# Montagem a partir das páginas

## Regra permanente de reconstrução

Um projeto de referência pode passar em todos os testes mesmo quando o aluno não consegue criar o primeiro arquivo. Antes de liberar uma edição, precisamos ver alguém chegar ao resultado usando o que a página ensina.

### Quando aplicar

| Mudança | Decisão na etapa C |
| --- | --- |
| Livro novo com projeto ou laboratório, inclusive retomada de um rascunho | Complete as provas de cada capítulo durante a escrita. Com a edição inteira pronta, faça as duas rodadas abaixo. |
| Atualização do livro ou projeto que possa alterar o percurso, mesmo em uma única página ou só em `project/` | Repita as duas rodadas do livro inteiro. Inclua explicações, ordem, exemplos, contratos, testes, respostas esperadas, dependências, migrações, comandos, anexos e versões do Docker. |
| Alteração compartilhada entre obras | Identifique as obras afetadas e cubra cada uma nas duas rodadas. |
| Só capa, metadado administrativo, guia interno ou correção tipográfica sem efeito sobre a aprendizagem e a execução | Registre por que o percurso não mudou e faça os testes da área. Uma letra em um comando, caminho ou valor esperado pode exigir a prova completa. Na dúvida, reconstrua. |

Um livro sem projeto executável continua sujeito à revisão editorial e às provas do que ensina. Não crie um aplicativo artificial só para preencher a ficha.

### Como organizar as duas rodadas

O coordenador cuida da referência e das correções. Separe **seis agentes independentes em duas rodadas de três**, todos diferentes do coordenador e entre si. Use contextos novos sem histórico herdado. Se houver menos vagas simultâneas, execute as tentativas em sequência. A independência exige separar as informações, mesmo quando os agentes compartilham o computador.

- **Um livro.** Os três agentes de cada rodada reconstruirão a obra inteira em pastas distintas. Peça atenção especial à sequência de instruções, às decisões que o texto deixa em aberto e à identificação de falhas e recuperação, respectivamente. Todos precisam tentar executar o percurso.
- **Um lote.** Divida os títulos entre os três agentes de cada rodada. Para cada livro, registre quem o recebeu em cada passagem. Nenhuma obra fica sem a segunda leitura. A [rodada dos 14 projetos](#como-os-seis-leitores-trabalharam) exemplifica essa divisão.

1. **Diagnóstico.** Fixe a edição e prepare uma entrada separada por leitor. Entregue só as páginas Markdown do idioma, um destino vazio e Docker com Compose. Mantenha fora do alcance do aluno o histórico, `project/`, o clone, anexos, soluções, validadores privados, relatórios e tentativas de outros agentes. O agente pode usar editor e Bash. Ferramentas de desenvolvimento rodam em Docker. Permita baixar imagens e dependências indicadas no livro. Não permita pesquisar soluções externas.
2. **Preservação.** Cada leitor recomeça na primeira página, acrescenta os arquivos em ordem e registra a primeira lacuna antes de improvisar. Guarde a árvore produzida, as permissões, os comandos e os resultados em área de ensaio. Congele todas as tentativas da rodada antes de revelar diferenças ou orientar mudanças. Nunca complete o trabalho do aluno copiando a referência.
3. **Confronto e correção.** O coordenador testa cópias das entregas em Docker e compara com o projeto de referência e o material distribuído. Corrija a origem de cada divergência. Se a referência estiver errada, corrija o projeto e os testes antes de alinhar livro e anexos. Se o problema for uma instrução ausente, ensine o passo e o motivo. Repita o controle, o erro específico e a recuperação.
4. **Confirmação.** Outros três agentes recebem apenas as páginas candidatas à publicação, sem dicas ou resultados da primeira turma. Começam do zero, mesmo se a rodada inicial tiver passado. Preserve as entregas e repita o confronto. Se ainda for preciso adivinhar um passo essencial, corrija e repita a confirmação da obra afetada com novos leitores. Uma mudança posterior que invalide a prova exige nova confirmação antes da liberação.

Use volumes, nomes de projeto e diretórios distintos. Não compartilhe serviços com dados de outra tentativa. Revise os comandos antes da execução, não monte o socket Docker nos laboratórios e não use contas reais. Se uma etapa pedir acesso privilegiado, reserve um ambiente descartável adequado. Registre o que o aluno rodou, o que o coordenador confirmou na entrega congelada e o que ficou para o executor do Actions.

### Como preparar uma entrada

Na raiz do acervo, ajuste o caminho de uma edição e execute este bloco uma vez por leitor. Guarde o diretório impresso para o ensaio. O preparador copia apenas páginas regulares do primeiro nível, incluindo o sumário. Recusa links simbólicos em vez de segui-los.

```bash
(
  set -eu
  idioma=books/csharp/cofre/pt-br
  test -d "$idioma" && test ! -L "$idioma" || exit 1
  rodada=$(mktemp -d)
  mkdir "$rodada/paginas" "$rodada/entrega"
  docker run --rm -i --network none --user "$(id -u):$(id -g)" \
    -v "$PWD/$idioma:/origem:ro" -v "$rodada/paginas:/paginas" \
    python:3.13-slim python - <<'PY'
from pathlib import Path
origem = Path("/origem")
paginas = sorted(origem.glob("*.md"))
if origem / "Sumário.md" not in paginas or len(paginas) < 2:
    raise SystemExit("Confira o idioma, o sumário e os capítulos.")
if any(p.is_symlink() or not p.is_file() for p in paginas):
    raise SystemExit("Revise os caminhos da edição.")
for pagina in paginas:
    (Path("/paginas") / pagina.name).write_bytes(pagina.read_bytes())
PY
  printf '%s\n' "$rodada"
)
```

Dê ao leitor acesso apenas a `paginas/` para leitura e `entrega/` para escrita. Confira esses limites no ambiente de delegação. A cópia acima separa os materiais, mas o próprio comando não restringe o acesso do agente ao sistema de arquivos. Preserve a entrada até a comparação.

**Pedido ao agente estudante**

> Você recebeu as páginas de uma obra e uma pasta vazia. Reconstrua o projeto capítulo por capítulo usando só essas páginas e Docker. Registre os comandos, o que esperava ver, o que aconteceu e a primeira instrução que exigiu adivinhação. Distinga o que escreveu, transcreveu, gerou e inferiu. Tente explicar por que o defeito previsto acontece, faça o teste e demonstre a recuperação. Se precisar de algo ausente, registre a dependência e continue apenas o que for possível. Não consulte anexos, repositórios, outras entregas ou soluções externas. Deixe o projeto e seu relato em locais separados dentro da entrega. Avise ao concluir e preserve os arquivos sem novas alterações.

Nos estudos históricos que ensinam por incrementos, tente primeiro com as páginas. Registre o ponto em que um recurso é indispensável. Verifique em ensaio separado os incrementos públicos previstos, sem pacotes de retomada ou solução pronta. Identifique o resultado como **reprodução com anexos**. Em obra nova, ensine nas páginas como construir a base. O pacote completo pode continuar como conveniência.

### Parecer que libera a entrega

| Evidência por obra | O que registrar |
| --- | --- |
| Edição e alcance | Revisão ou identificação da cópia exata, idioma, motivo da revisão e capítulos cobertos. Se dispensada a reconstrução, descreva o motivo. |
| Tentativas | Rodada, identificador do agente, insumos, etapa alcançada, primeira lacuna e escolhas inferidas. Separe transcrição automatizada, implementação própria e artefatos gerados. |
| Comparação | Para arquivos prometidos como idênticos, confira caminhos, bytes e permissão de execução. Para soluções abertas, demonstre equivalência de contratos, dados, efeitos e erros. Justifique diferenças de geração. |
| Provas | Comando em Docker, entrada, resultado esperado e observado, falha pelo motivo previsto e recuperação. Registre a correção, quem repetiu, limites de ambiente e pendências. |
| Decisão | Identifique a edição aprovada e o caminho do parecer em `docs/metodologia/`. Atualize a [memória do ciclo](memoria.md#como-acompanhar-cada-ciclo). |

Conclua C quando a confirmação demonstrar o percurso prometido sem ajuda externa e as divergências relevantes estiverem explicadas ou corrigidas. Se faltar agente independente, evidência ou ambiente indispensável, registre o bloqueio e mantenha a nova versão local. Respeite o escopo e a autorização de publicação. Não exponha credenciais, bancos ou cópias de trabalho no parecer.

O [verificador automático](../../.github/montagem.mjs) compara arquivos em formatos conhecidos. Os agentes precisam ainda verificar a sequência, explicar decisões e resolver ao menos uma variação proposta pela obra. Uma transcrição idêntica é evidência de reprodução. Registre separadamente a leitura-piloto humana.

---

## Qual pergunta estávamos testando

Em 20 de dezembro de 2026, partimos de `04ee2ba` do acervo e do leitor `224f8b0`. A [auditoria das 32 obras](auditoria-32/README.md) e a [revisão de modernidade](modernidade/README.md) já verificavam a experiência com os materiais oferecidos. Faltava separar, em 14 projetos, o que o estudante montava do que a base pronta entregava.

Nas 18 obras restantes já havia uma tentativa iniciada em pasta vazia. Esse grupo inclui os estudos de caso [Balcão](auditoria-32/eshop-on-web.md) e [Encontros](auditoria-32/mymeetings.md), que começam sem solução montada e distribuem incrementos por capítulo. Esses dois percursos ainda usam anexos. Esta rodada não os classifica como reprodução exclusiva de Markdown.

## Como os seis leitores trabalharam

1. Três agentes sem histórico receberam, em pastas separadas, somente os 217 arquivos Markdown da edição anterior e acesso ao Docker. Um ficou com dez projetos de aulas C#, outro com Cofre e Frota e o terceiro com os dois laboratórios operacionais. Não podiam consultar projetos, anexos ou material externo. Conservamos as tentativas antes da comparação.
2. Conferimos o que precisaram improvisar. Os 156 blocos de aula dos dez primeiros projetos eram recuperáveis. Na primeira montagem, 47 etapas cumulativas compilaram e 33 completaram execução, recusa prevista e recuperação. Outras nove funcionaram como recortes. A tentativa não dispunha de todas as dependências. Essa medida descreve o ensaio, não uma limitação universal do código.
3. Como editores, usamos o código já distribuído nos pacotes para ensinar as partes ausentes. Mantivemos o download como atalho. O primeiro capítulo encaminha à montagem. Os cadernos explicam por que cada grupo de arquivos existe, como conferir a montagem e onde retomar a narrativa. No Cofre, os arquivos que mudam ficam na própria aula.
4. Três novos agentes, sem o parecer nem a tentativa inicial, receberam as 243 páginas dos mesmos livros já com os cadernos. Transcreveram os blocos em Docker, criaram os diretórios e geraram as duas travas da web a partir dos comandos do texto. Comparamos cada entrega congelada com o pacote e com os caminhos correspondentes de `project/`. Não fornecemos as ferramentas privadas de validação como parte da solução.
5. Depois da segunda leitura, esclarecemos a sequência de preparação e a distinção entre as duas formas de começar. Acrescentamos ao Pátio a distribuição opcional no capítulo 3 e a testamos separadamente. Documentação, licenças e diagramas de texto entram na comparação. Estado de execução e ferramentas editoriais privadas ficam de fora.

## Parecer por livro

A coluna inicial mede quantas aulas cumulativas terminaram a prova completa antes da correção. O traço indica que aquele laboratório usou outro tipo de ensaio. A última contagem é de arquivos idênticos, incluindo o atributo de execução, sobre o total distribuído.

| Projeto | Ciclos iniciais | Arquivos finais | Lacuna e correção |
| --- | ---: | ---: | --- |
| [Esteira](../../books/csharp/esteira/pt-br/Sum%C3%A1rio.md) | 13/20 | 33/33 | O seletor de aula e o destino dos lotes mudavam o sentido da prova. Acrescentamos o montador e o roteiro de diagnóstico. A aula 13 volta pelo bloco da própria página. |
| [Conector](../../books/csharp/conector/pt-br/Sum%C3%A1rio.md) | 3/16 | 34/34 | A leitura em C# não substitui a passagem pelo caixa Go e pelo painel TypeScript. Incluímos os dois contratos completos, os dois clientes e a construção do portal. |
| [Condomínio](../../books/csharp/condominio/pt-br/Sum%C3%A1rio.md) | 3/16 | 28/28 | A primeira tentativa precisou deduzir o papel de banco e o diretório gravável. O leitor consegue seguir a conexão desde o pedido até o usuário da sessão. |
| [Viagem](../../books/csharp/viagem/pt-br/Sum%C3%A1rio.md) | 1/16 | 30/30 | O contrato não bastava para gerar os dois lados de gRPC. O projeto, a trava e a composição permitem usar também o intermediário e o painel. |
| [Central](../../books/csharp/central/pt-br/Sum%C3%A1rio.md) | 6/14 | 26/26 | A criação do par servidor e cliente estava implícita. O exercício agora separa receber uma resposta de confirmar a entrega da conversa. |
| [Placar](../../books/csharp/placar/pt-br/Sum%C3%A1rio.md) | 1/15 | 27/27 | O primeiro leitor escolheu por conta própria o pacote Redis. A edição mostra a versão resolvida, como a chave chega ao cliente e onde vive a cópia persistente. |
| [Acervo](../../books/csharp/acervo/pt-br/Sum%C3%A1rio.md) | 1/14 | 26/26 | O leitor tinha a consulta, sem o nó de busca para atendê-la. A bancada inclui PostgreSQL e OpenSearch, com a prova da troca de índice. |
| [Galeria](../../books/csharp/galeria/pt-br/Sum%C3%A1rio.md) | 1/14 | 26/26 | O teste da primeira etiqueta bastava em memória. O texto agora inclui o servidor, o cliente e as dependências para conferir o corpo transportado. |
| [Razão](../../books/csharp/razao/pt-br/Sum%C3%A1rio.md) | 4/15 | 27/27 | As primeiras operações cabiam em memória. A montagem detalha as conexões usadas para observar o que outra sessão consegue ler. |
| [Legado](../../books/csharp/legado/pt-br/Sum%C3%A1rio.md) | 0/16 | 28/28 | A primeira aula já exige o banco. A execução de caracterização passa a vir depois de salvar o código na rota manual. |
| [Cofre](../../books/csharp/cofre/pt-br/Sum%C3%A1rio.md) | — | 38/38 | As dez etapas próprias usaram um adaptador SQL e uma pasta temporária para objetos. Incluímos as sobreposições completas, o simulador S3 e uma alteração controlada por aula. |
| [Frota](../../books/csharp/frota/pt-br/Sum%C3%A1rio.md) | — | 31/31 | O primeiro leitor obteve a placa e os roteiros sem o empacotamento do nó. A montagem liga cada parte à página correspondente e repete a conferência do contexto. |
| [Pátio](../../books/csharp/patio/pt-br/Sum%C3%A1rio.md) | — | 84/84 | Os testes de banco e de API isolados ainda exigiam inferir as integrações. O roteiro inclui a montagem, a trava web e a distribuição limpa para o capítulo 3. |
| [Travessa](../../books/csharp/travessa/pt-br/Sum%C3%A1rio.md) | — | 81/81 | A primeira replicação real funcionou sem o percurso completo da entrada até o banco. As sete partes conectam sessão, roteamento, repetição, promoção e diagnóstico. |

## Como repetir

Na raiz do acervo, use a mesma entrada da validação editorial em um contêiner de leitura.

```bash
docker run --rm --network none --user "$(id -u):$(id -g)" \
  -v "$PWD:/acervo:ro" -w /acervo node:26-bookworm-slim node .github/editorial.mjs
```

O [verificador](../../.github/montagem.mjs) recebe as páginas e só depois abre a lista do pacote e as fontes. A etapa estática trabalha com resumos SHA-256. Os [controles](../../.github/testar-montagem.mjs) exercitam arquivos repetidos, caminhos inválidos, quebra final, ausência de bloco e cercas Markdown aninhadas. O leitor e a conferência de direitos devem interpretar da mesma forma os exemplos de Markdown incluídos dentro de outros blocos.

- Nas páginas de montagem e nas etapas do Cofre, use `### Arquivo` ou `### Executável` com o caminho relativo entre crases, uma linha em branco e o bloco integral. Indique ` · sem quebra final` nos casos em que a última linha não termina com LF. Identifique o comando de permissão para quem está escrevendo à mão.
- Os dez projetos de aulas C# usam o bloco `csharp` único de cada capítulo. Frota usa o bloco `sh` da aula e a tabela de arquivos auxiliares da montagem. Atualize o mapa da conferência se o formato mudar.
- Nas duas aplicações web, a verificação sem rede confere a impressão declarada contra a trava versionada. A regeneração efetiva exige internet e uma pasta nova só com o manifesto. Use a receita da Montagem B de cada livro e confira a soma antes de aceitar a atualização.
- O teste por obra no Actions compara o pacote com o projeto e executa o roteiro editorial de cada livro. Para repetir a experiência independente, entregue apenas cópias dos Markdown ao estudante, congele a resposta e teste cópias dela em Docker. Não execute comandos extraídos da prosa sem revisão. Reserve o nó privilegiado do Frota a um executor descartável.

A igualdade de 519 arquivos mede reprodutibilidade. Uma solução alternativa pode cumprir o mesmo contrato sem ser idêntica. Conferir o aprendizado ainda requer explicar a falha, testar a recuperação e observar alguém resolvendo o problema sem conhecer a resposta.

## Entrega em produção

A [execução do acervo](https://github.com/caranguejo-mg/tucanuvem-library/actions/runs/50614981519) validou e ativou a revisão [`4d02de9959`](https://github.com/caranguejo-mg/tucanuvem-library/commit/4d02de9959c00901c67453d71929f9a66c02faad). Os 14 testes de projeto, a conferência geral e a sincronização do R2 terminaram com sucesso. O publicador enviou 66 objetos, reindexou 65 páginas e reutilizou 18 livros. A seleção dispensou os dois estudos de caso. O código do leitor e os pacotes para download permaneceram iguais.

| Livro e primeiro caderno | Revisão | Laboratório | Páginas e recursos conferidos |
| --- | --- | --- | --- |
| [Acervo](https://tucanuvem.up.railway.app/livros/busca-e-indexacao-com-opensearch-1-edicao-2026-12-19/pt-br/montagem-a-uma-unica-cedilha) | [`3dfb46018`](https://github.com/caranguejo-mg/tucanuvem-library/commit/3dfb46018b57739c6811743671b3e7580458b5a5) | [Actions](https://github.com/caranguejo-mg/tucanuvem-library/actions/runs/50614981519/job/156180276924) | 16 + 6 |
| [Central](https://tucanuvem.up.railway.app/livros/comunicacao-em-tempo-real-com-signalr-websockets-e-sse-1-edicao-2026-12-19/pt-br/montagem-a-quando-acender-o-sinal-de-entregue) | [`56bc37dd4`](https://github.com/caranguejo-mg/tucanuvem-library/commit/56bc37dd4f5f2ce45fb18956d98ade092d736a6a) | [Actions](https://github.com/caranguejo-mg/tucanuvem-library/actions/runs/50614981519/job/156180276931) | 16 + 6 |
| [Cofre](https://tucanuvem.up.railway.app/livros/seguranca-de-apis-com-asp-net-core-1-edicao-2026-12-18/pt-br/montagem-a-o-recibo-e-a-oficina) | [`5f69f7503`](https://github.com/caranguejo-mg/tucanuvem-library/commit/5f69f7503d29e837ac898de8cb23294cc49c0543) | [Actions](https://github.com/caranguejo-mg/tucanuvem-library/actions/runs/50614981519/job/156180276925) | 12 + 3 |
| [Condomínio](https://tucanuvem.up.railway.app/livros/aplicacoes-saas-e-multi-tenancy-com-asp-net-core-1-edicao-2026-12-19/pt-br/montagem-a-o-apartamento-que-aparece-duas-vezes) | [`dcb18a3e1`](https://github.com/caranguejo-mg/tucanuvem-library/commit/dcb18a3e15ec3c1ef7ac715d5c480dfc70a7d114) | [Actions](https://github.com/caranguejo-mg/tucanuvem-library/actions/runs/50614981519/job/156180276905) | 18 + 6 |
| [Conector](https://tucanuvem.up.railway.app/livros/design-avancado-de-apis-e-integracoes-publicas-1-edicao-2026-12-19/pt-br/montagem-a-dois-caixas-leem-a-mesma-etiqueta) | [`b1debf68e`](https://github.com/caranguejo-mg/tucanuvem-library/commit/b1debf68eed64a5a498d084a252be921397252e3) | [Actions](https://github.com/caranguejo-mg/tucanuvem-library/actions/runs/50614981519/job/156180276904) | 18 + 6 |
| [Esteira](https://tucanuvem.up.railway.app/livros/programacao-assincrona-concorrencia-e-internals-do-net-1-edicao-2026-12-19/pt-br/montagem-a-uma-posicao-para-cada-linha) | [`ce9253f35`](https://github.com/caranguejo-mg/tucanuvem-library/commit/ce9253f35c9c3f9f0deb063eb51ce289b5664dc4) | [Actions](https://github.com/caranguejo-mg/tucanuvem-library/actions/runs/50614981519/job/156180276890) | 22 + 6 |
| [Frota](https://tucanuvem.up.railway.app/livros/kubernetes-para-aplicacoes-net-1-edicao-2026-12-19/pt-br/montagem-a-antes-de-ligar-a-placa) | [`95d3f5578`](https://github.com/caranguejo-mg/tucanuvem-library/commit/95d3f5578607dbe95ff9906f339e79be63382513) | [Actions](https://github.com/caranguejo-mg/tucanuvem-library/actions/runs/50614981519/job/156180276911) | 16 + 6 |
| [Galeria](https://tucanuvem.up.railway.app/livros/graphql-com-asp-net-core-1-edicao-2026-12-19/pt-br/montagem-a-uma-etiqueta-sem-o-verso-da-ficha) | [`d94f80e52`](https://github.com/caranguejo-mg/tucanuvem-library/commit/d94f80e5231bd8db7c60cfbf34edbf71daf993a9) | [Actions](https://github.com/caranguejo-mg/tucanuvem-library/actions/runs/50614981519/job/156180276972) | 16 + 6 |
| [Legado](https://tucanuvem.up.railway.app/livros/arquitetura-evolutiva-e-modernizacao-de-sistemas-legados-1-edicao-2026-12-19/pt-br/montagem-a-uma-ficha-antes-da-mudanca) | [`5a5dc43cb`](https://github.com/caranguejo-mg/tucanuvem-library/commit/5a5dc43cb94cc388e7122a1ffa2532dea469aa78) | [Actions](https://github.com/caranguejo-mg/tucanuvem-library/actions/runs/50614981519/job/156180276977) | 18 + 6 |
| [Pátio](https://tucanuvem.up.railway.app/livros/minha-primeira-vps-em-producao-1-edicao-2026-12-18/pt-br/montagem-a-uma-oficina-com-duas-chaves) | [`5a2a90a05`](https://github.com/caranguejo-mg/tucanuvem-library/commit/5a2a90a05407077924938202803a3d2a90c72610) | [Actions](https://github.com/caranguejo-mg/tucanuvem-library/actions/runs/50614981519/job/156180276920) | 19 + 13 |
| [Placar](https://tucanuvem.up.railway.app/livros/redis-avancado-e-sistemas-de-cache-distribuido-1-edicao-2026-12-19/pt-br/montagem-a-dois-atletas-no-mesmo-segundo) | [`4d22e9944`](https://github.com/caranguejo-mg/tucanuvem-library/commit/4d22e994404f7959968492e72012da1dc7219023) | [Actions](https://github.com/caranguejo-mg/tucanuvem-library/actions/runs/50614981519/job/156180276994) | 17 + 6 |
| [Razão](https://tucanuvem.up.railway.app/livros/processamento-financeiro-e-consistencia-de-dados-1-edicao-2026-12-19/pt-br/montagem-a-onde-foram-parar-os-centavos) | [`cc4d086b7`](https://github.com/caranguejo-mg/tucanuvem-library/commit/cc4d086b7c6cf5f5d91eb63bc3f8dcce37c2bddf) | [Actions](https://github.com/caranguejo-mg/tucanuvem-library/actions/runs/50614981519/job/156180276958) | 17 + 6 |
| [Travessa](https://tucanuvem.up.railway.app/livros/infraestrutura-distribuida-no-meu-linux-1-edicao-2026-12-18/pt-br/montagem-a-um-pedido-em-duas-bancadas) | [`ec3e221e1`](https://github.com/caranguejo-mg/tucanuvem-library/commit/ec3e221e14e744b499131f17066b3c6d308d0758) | [Actions](https://github.com/caranguejo-mg/tucanuvem-library/actions/runs/50614981519/job/156180276927) | 20 + 14 |
| [Viagem](https://tucanuvem.up.railway.app/livros/sistemas-distribuidos-e-microsservicos-com-net-1-edicao-2026-12-19/pt-br/montagem-a-a-reserva-vista-do-balcao) | [`852349563`](https://github.com/caranguejo-mg/tucanuvem-library/commit/85234956376881ebcc0c52875a5fe755197069c0) | [Actions](https://github.com/caranguejo-mg/tucanuvem-library/actions/runs/50614981519/job/156180276887) | 18 + 6 |

### O que vimos nas cópias dos estudantes

- Nos dez projetos de aulas C#, o Docker executou 156 etapas em ordem com acerto, rejeição pelo motivo previsto e nova execução correta. O ambiente local precisou de sub-redes livres exclusivas para os testes. A configuração didática ficou intacta.
- No Cofre verificamos as dez recusas e as dez recuperações com PostgreSQL e o simulador S3. Em Frota conferimos os arquivos e construímos as imagens sem iniciar um nó privilegiado na máquina de trabalho. O executor descartável do Actions testou o K3s e as 14 aulas.
- No Pátio trocamos uma revisão, voltamos, restauramos em outro banco, provocamos 502 em uma aplicação e verificamos uma escrita na outra depois da recuperação. Na distribuição manual, arquivos de estado e configuração local ficaram de fora. As contraprovas recusaram link simbólico e sobrescrita.
- Na Travessa percorremos a bancada até a aula 12 com promoção por surpresa, observação e recuperação do incidente. A prova dos dois volumes de operação é local e descartável. Não criamos VPS, não provisionamos máquinas virtuais e não alteramos domínios de clientes.

### Leitura e entrega

Os 32 testes do leitor passaram. Conferimos 530 blocos de código por tema nas páginas alteradas em Chromium, em 360 e 1.280 pixels. Após a ativação, comparamos as 243 páginas renderizadas e os 96 recursos dessas edições com os respectivos resumos locais. As rotas de projeto privado e de um título retirado retornaram 404. O Ctrl + K levou a uma passagem do primeiro caderno de cada uma das 14 obras, localmente e no domínio público.
