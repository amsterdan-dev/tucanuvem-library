# (3/34) Pauta · projeto e montagem independente

Revisão de *APIs REST com ASP.NET Core* em português, capítulos 1 a 16. A base foi o commit local `7ba6ab2` do acervo. O [projeto](../../books/csharp/pauta/project/README.md) e o [livro](../../books/csharp/pauta/pt-br/Sumário.md) passam pelas mesmas alterações de comportamento.

## Duas fases técnicas

Três agentes examinaram contrato, persistência e bancada local. A coordenação ensaiou as hipóteses e corrigiu a referência. Outros três agentes revisaram a candidata e voltaram aos pontos alterados na segunda fase. Os ensaios usaram Docker, dados fictícios, serviços locais e bancos isolados. As alterações propositais ocorreram apenas em cópias de ensaio.

| Caso | Evidência e correção |
| --- | --- |
| Encerramento concorrente | Em duas cópias instrumentadas, pausei o encerramento entre o UPDATE sem linhas e a leitura. Abri o ID previsto e liberei a consulta. O código antigo respondeu 204 ao encerrar o 43. O novo respondeu 404 para a tentativa anterior à criação do 44. Ambos continuaram abertos no GET. O novo código exige confirmação de estado fechado para repetir um sucesso. |
| Falha simulada | Comparei o campo `requestId` do problema 500 com o cabeçalho da mesma resposta. A comparação falhou no original e passou depois de adiar a escrita do cabeçalho até `OnStarting`. |
| Condições combinadas | Com `If-Match` de outra versão e `If-None-Match: *`, o GET antigo retornou 304. No PUT com a etiqueta correta e o mesmo veto, houve 204 e mudança de conteúdo. Os dois passaram a responder 412 sem mudança. A prova inclui o caso com duas candidatas em que só uma é excluída. O contrato OpenAPI e a explicação seguem a [ordem das precondições da RFC 9110](https://www.rfc-editor.org/rfc/rfc9110.html#section-13.2.2). |
| Cobertura dos dois modos | Forcei a seleção de minimal nas duas execuções. A prova antiga aceitou a troca. A nova detectou o filtro incorreto. Com MVC restaurado, as duas passaram. A prova com banco identifica a variante de cada resposta. |
| Conservação da ficha | A suíte em memória compara a ficha após as recusas 401 e 403 e detecta uma inserção indevida após a recusa de um título com caractere nulo. Uma edição entre repetições do POST distingue a ficha atual do recibo original. Entradas vazias ou repetidas são testadas nos três filtros. |
| Controles do banco | Em Production, a criação da sessão fictícia é recusada até pelo loopback. Em Development, a mesma bancada permite ao supervisor fechar. O segundo encerramento conserva a etiqueta. Ambas as instâncias recusam uma nova edição e conservam a ficha encerrada. A prova verifica duas criações iguais sem chave, prioridades e o cursor. |
| Paginação | Na cópia em que a consulta SQL buscava só `limit` linhas, a prova parou ao conferir o cursor da primeira página. Com `limit + 1` as duas réplicas retornaram o cursor, o próximo ID e depois o fim da lista. O capítulo final explica por que essa leitura não representa uma fotografia durante novas aberturas. |
| Segunda passagem pela referência | Na reconstrução, um PUT com a versão atual e uma exclusão sem aspas ainda gravou. Agora listas malformadas e misturas de curinga e etiquetas recebem 400. O teste também compara corpo e versão depois das recusas. |
| Documento emprestado da outra variante | Retirar a declaração de 428 só da minimal ainda deixava 428 no documento. Retirá-la só do controller fazia o código sumir também na minimal. Restringimos `AddControllers` ao modo MVC. Nessa condição apareceu uma diferença de rota entre `{id:int}` e `{id}`. O transformador passou a reconhecer o parâmetro pelo nome e pela origem nos metadados. Conferimos os três caminhos, as etiquetas, os dois cabeçalhos condicionais, os códigos de erro e o esquema Bearer nas duas APIs. |

## Montagens em pasta vazia

As turmas receberam apenas as 17 páginas da edição em português. Identificamos cada conjunto pelos 12 primeiros dígitos hexadecimais do SHA-256 das páginas Markdown concatenadas em ordem de nome. Cada agente teve uma pasta exclusiva e automatizou a transcrição a partir da sequência do sumário. O isolamento de leitura foi por instrução em uma máquina compartilhada. A coordenação guardou as árvores, os relatos e as saídas locais.

| Estudante | Edição | Percurso e resultado |
| --- | --- | --- |
| pauta_a1 | `b77780411846` | Até a aula 16 sem improvisar substituições. Reproduziu a perda da atualização nos dois sentidos e a alteração de `errors`. Distinguiu o 400 de `If-Match` da aceitação indevida de uma exclusão inválida. Faltava exigir a declaração de 428 no documento. |
| pauta_a2 | `b77780411846` | Montagem e compilação final. Na aula 11, a primeira página trouxe o ID 42, mas o cursor adulterado indicou zero. A segunda repetiu 42 e a comparação antiga aceitou a repetição. A restauração devolveu 43 e 44. Demonstrou a disputa em memória nas duas ordens. |
| pauta_a3 | `b77780411846` | Na aula 7, a experiência pedia mudar a prioridade, mas reenviava o valor original. Chegou à aula 16. Reproduziu uma mensagem de validação vazia, uma página de urgentes sem continuação, duplicatas não detectadas pelo recibo e a descrição de MVC que escondia a retirada do 412 na minimal. |
| pauta_b1 | `3f38f567d7bc` | Montou os 31 arquivos, compilou as etapas 11 e 12 e conciliou as duas ordens de gravação. Indicou a dependência indevida do README para a retomada e a explicação incorreta de `--argjson`. |
| pauta_b2 | `3f38f567d7bc` | A primeira dúvida foi por que escolher escopo por requisição no capítulo 5. Retirou a comparação de versão e obteve dois sucessos com perda de prioridade. Ao restaurar o código, confirmou o conflito e a recuperação. Pediu uma previsão sobre etiquetas fracas e a identificação do vencedor no terminal. |
| pauta_b3 | `3f38f567d7bc` | Montou os 16 capítulos e compilou a etapa 12. Conferiu o conflito e a conciliação nas duas ordens. Na etapa 10, era difícil localizar a asserção de 422 que falhara. Pediu distinguir a saída do exercício com defeito da execução restaurada no capítulo final. |
| pauta_c1 | `5ffa6c319d9c` | Montou sem escolhas adicionais e executou as etapas 11 e 12. Sinalizou a diferença entre exigir conteúdo e exigir uma lista de mensagens. No capítulo 13, a repetição manual descartava a resposta a ser observada. |
| pauta_c2 | `5ffa6c319d9c` | Concluiu a montagem e ensaiou as duas ordens em memória. Observou que duas cópias podiam atingir o mesmo container e que a comparação da versão precisava envolver o 412. Sugeriu conferir também o recibo depois de reiniciar os processos. |
| pauta_c3 | `5ffa6c319d9c` | Na etapa 12, reenviar o formulário antigo com a nova etiqueta fez a prioridade voltar a normal apesar do 204. Refez a conciliação nas duas ordens. Percebeu que, se Ana vencer, é a prioridade que distingue o recibo da edição. |
| pauta_d1 | `b587b067b744` | Todas as âncoras tinham alvo único. Compilou as etapas 3 e 14, trocou e restaurou o tempo de vida do armazenamento e observou 204, 412 e 204 nas duas ordens. Consultou inicialmente o estado Git e o resumo de arquitetura do leitor, sem acesso ao projeto de referência ou às outras tentativas. Não identificou impedimentos. |
| pauta_d2 | `b587b067b744` | Montagem completa. A alteração de singleton para serviço por requisição perdeu a prioridade entre PUT e GET apesar do 204. O retorno ao singleton recuperou a persistência entre pedidos. Não precisou completar instruções. |
| pauta_d3 | `b587b067b744` | Preservou a etapa 11 e executou as etapas 3 e 12. Reproduziu a perda de prioridade por mudança de escopo e por enviar o formulário antigo com etiqueta nova. A conciliação passou nas duas ordens. Sem erro relevante nos exercícios examinados. |

Cada estudante chegou ao fim com 31 arquivos ensinados. A comparação é feita contra a edição que cada turma recebeu. A coordenação verificou a equivalência dos arquivos em bytes, o atalho executável e a execução dos roteiros via Bash. A compilação e os arquivos temporários dos testes ficam fora da árvore comparada. Os estudantes não receberam as soluções nem o projeto pronto. As integrações com PostgreSQL foram centralizadas.

## O que mudou entre as leituras

- Após A, refizemos o exercício de prioridade do capítulo 7 e incluímos um segundo urgente no capítulo 11. Nas etapas montadas, a tentativa de mudar a prioridade encontrou 409 e o membro inesperado encontrou 400. O GET manteve a ficha fechada e a prioridade normal. Com o cursor 44, promover o 43 deixou somente o 45 na continuação. Uma leitura desde o início encontrou 43, 44 e 45.
- O sumário passou a distinguir a demonstração em ordem escolhida da disputa sem ordem garantida. O capítulo 12 apresenta a comparação forte e a fraca em função do cabeçalho. A regressão deliberada do OpenAPI revelou o registro de MVC na variante minimal. A nova prova detectou o cursor zero, o recibo trocado pela ficha editada, a lista de mensagens vazia e a retirada isolada das declarações de 412 e 428. Ambas as variantes passaram após a restauração.
- Após B, explicamos o escopo de `Actions`, a origem dos IDs passados ao `jq`, a preservação da etapa 11 e o prefixo `W/`. Os três leitores perceberam que limitar tentativas não garantia o prazo para demonstrar o cancelamento. O teste agora limita cada consulta curta a um segundo e exige recuperação antes de seis segundos desde o início da experiência. A mudança da prova motivou a confirmação integral com a turma C.
- A turma C levou a separar as cópias por nome e porta, identificar o modo no início da prova e comparar corpo e etiqueta imediatamente antes e depois da recusa. A aula 12 agora permite provocar perda de dados mesmo com etiqueta recente. Na 16, os campos do vencedor aparecem junto das respostas e o aluno pode reenviar o pedido original após reiniciar os dois processos. A turma D recebeu as páginas completas com essas alterações.

## Repetição local

Na raiz do acervo, use os comandos abaixo com Docker e a bancada do leitor disponíveis. Quando o Docker não dispõe de faixas automáticas, selecione uma sub-rede livre para o ensaio com `TUCANUVEM_REDE_ENSAIO`.

```bash
python3 -B books/csharp/pauta/project/scripts/etapas.py
bash .github/validar-livro.sh pauta
TUCANUVEM_LIVROS='["csharp/pauta"]' node .github/selecionados.mjs
```

A coordenação usou o laboratório do leitor para executar o serviço `livro` de `compose.editorial.yaml` e o serviço `testes` de `compose.pg.yaml`. A reconstrução compilou e exercitou as 16 etapas, inclusive a atualização perdida, o erro simulado, as duas variantes da API, o cancelamento e o cliente de uma versão anterior. No ensaio com PostgreSQL 18.7, o par de escritas produziu um 204 e um 412. Os dois processos leram o mesmo vencedor e o POST repetido preservou tanto o recibo original quanto a edição posterior.

O exercício de remover `AND NOT closed` só do encerramento produziu a mensagem prevista sobre a troca de versão na segunda chamada. O teste completo usa o predicado restaurado. Na demonstração manual em memória, a coordenação iniciou um processo novo a cada ordem. Ana primeiro preservou “Erro ao imprmir” e a prioridade urgente. Bruno primeiro deixou “Erro ao imprimir” e a prioridade normal. Em ambos os casos o segundo pedido recebeu 412.

Também trocamos `errors` por `campos` e removemos o token da espera em cópias separadas. Os diagnósticos localizaram o 422 incompleto e a vaga que continuava ocupada. A restauração recuperou os dois modos. Repetimos o exercício com banco independente, reiniciando minimal e MVC. Uma falha no primeiro roteiro de observação deixou de repassar o ID ao verificador final. Corrigimos esse roteiro e repetimos em banco vazio. Bruno recebeu 204 e Ana recebeu 412. Após o reinício, a abertura com a mesma chave retornou 201, o endereço do 43 e o recibo inicial aberto. O GET continuou trazendo “Impressora B”, prioridade normal e estado encerrado. A contagem permaneceu em cinco linhas.

## Decisão

A edição D, `b587b067b744`, teve três reconstruções equivalentes à referência. Nas três, o conteúdo dos 31 arquivos coincidiu byte a byte e `m` ficou executável. Os três roteiros auxiliares `.sh` ficaram sem o bit de execução nessas montagens. Todos são chamados por `bash`, como no texto, e a execução independe desse bit. As diferenças das primeiras turmas correspondem às revisões feitas entre as leituras. Não ficou pendência relevante no percurso avaliado.

A avaliação foi local e feita por agentes. Não mede o desempenho de uma turma humana, carga sustentada ou a operação em produção. Reiniciar os processos preservando o banco tampouco demonstra restauração a partir de backup. Sem publicação.
