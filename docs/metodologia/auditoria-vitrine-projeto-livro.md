# (17/34) Vitrine · Desempenho, observabilidade e operação de APIs

Revisão local em português a partir de `ddc1fda`. Comecei pelo [projeto](../../books/csharp/vitrine/project/README.md). Depois da revisão técnica, conferi a montagem a partir do [sumário](../../books/csharp/vitrine/pt-br/Sumário.md). Usei bancos de laboratório e preços fictícios. O atraso do estoque é simulado. O PostgreSQL, o Redis e o k6 são reais.

## Primeira fase técnica

Três revisores examinaram o comportamento das buscas, a qualidade da medição e a execução do laboratório. Uma mesma resposta de cinco produtos escondia diferenças importantes.

1. **Cache.** Troquei os dois caminhos de cache por consultas diretas ao estoque. A conferência antiga do primeiro resultado aceitava essa configuração. Agora o teste faz duas buscas em uma instância e outra em uma vizinha. Com uma chamada ao estoque por lote, o total precisa ser três sem cache, dois com memória local e um com Redis. O teste dá um prefixo exclusivo às duas instâncias e espera a escrita no segundo nível antes de iniciar a consulta da vizinha.
2. **Chamadas e rastreamento.** Dupliquei a chamada de lote dentro do mesmo intervalo. Continuava havendo dez posições distintas. O espião passou a guardar todas as posições e a contar chamadas, separadamente dos intervalos. Também atribuí à primeira loja todas as medições. O teste passou a conferir a identidade da loja no histograma e no intervalo, inclusive em uma leitura bem-sucedida de cada loja.
3. **Operação.** Depois de recusar a busca excedente com 429, o teste exige uma busca aceita após liberar a vaga. Na restauração, uma consulta a uma base inexistente passou pela comparação antiga de dano. O hash da entrada vazia era diferente. Ao atribuir o resultado antes da comparação, o mesmo exercício interrompeu o roteiro com código 2. O nome de cada ensaio usa um identificador aleatório para separar os recursos temporários.
4. **Carga.** Mudar a proporção para dez buscas da segunda loja produziu 50 respostas corretas, 80% no prazo e o código 99 esperado na versão lenta. O gerador agora conta essas buscas e o roteiro exige cinco, inclusive quando espera a violação de latência. O ensaio recusou a distribuição adulterada.

### Contraprovas

Com os três primeiros defeitos de código juntos, a suíte original passou nos 44 casos. Executei `dotnet build tests/Checks -warnaserror` e `dotnet test --project tests/Checks --no-build --minimum-expected-tests 44` em cópias com os testes revistos. Sete casos acusaram defeitos. Retirar somente a ligação com Redis fez falhar o caso de Redis. Desviar somente os dois caminhos do cache para a origem falhou nos modos local e Redis. Marcar sempre a loja 2 no intervalo falhou na leitura da loja 1. Depois da restauração, passaram os 44 casos.

## Segunda fase técnica

A leitura de configuração não deixou pendência relevante. O segundo revisor identificou uma candidata que ainda poderia passar pela versão lenta com preços certos e revisões ausentes. O terceiro mostrou que um erro de extração da etapa 7 podia ser encoberto ao entrar e testar uma cópia anterior. A extração agora faz parte do bloco que para no primeiro erro. Os dois revisores confirmaram as mudanças.

Passei ao k6 o contrato de cada implantação. Cada resposta exige a sequência das revisões de sua loja na versão nova e ausência do campo após o recuo. Retirar a revisão só da segunda loja na implementação lenta baixou a proporção correta a 45/50. O roteiro interrompeu a experiência mesmo com o código 99 e o p95 alto esperados.

### Ensaio Release

Rodei a receita de `scripts/rede.sh` em uma cópia com o identificador e a sub-rede da bancada temporária local. O gerador fez 45 buscas da primeira loja e 5 da segunda em cada janela. Nenhuma iteração perdida. Houve 50 respostas corretas por janela.

| Configuração | Buscas boas | p95 do k6 em ms |
| --- | --- | --- |
| Candidata lenta | 45 | 1.207,55 |
| Recuo com a coluna preservada | 50 | 125 |
| Candidata em lote | 50 | 124 |
| API ligada à base restaurada | 50 | 124,55 |

O roteiro exigiu a alteração do resumo da tabela e a recusa HTTP pelo verificador de preços, restaurou o backup em outra base e conferiu a igualdade das linhas e as duas lojas. A parada normal encerrou o ensaio. As medições caracterizam esta execução com atraso artificial. Não estimam capacidade de produção nem comprovam o objetivo de 28 dias.

## Montagem pelo livro

A primeira entrada de leitura (`4248b118e5fd`) reuniu as 14 páginas, incluindo o sumário. Conferi 27 destinos locais e a sintaxe dos 44 blocos de terminal das aulas e do manual, distinguindo comandos de fragmentos para substituir em arquivos. O extrator reconstruiu 39 arquivos a partir dos capítulos, com 51 substituições em ordem.

Os três agentes partiram de pastas vazias e receberam só as páginas e acesso ao Docker. Congelei as tentativas antes da comparação. As três reconstruções assistidas por scripts coincidiram com os 39 arquivos, inclusive nas permissões. A validação das 13 etapas acusou os 19 defeitos provocados, e os três projetos reconstruídos passaram, cada um, nos 44 testes em cópias separadas.

- A1 alterou a revisão do terceiro produto da loja 2. O programa de prova recusou a alteração e aprovou a restauração. A conferência precisava isolar esse campo.
- A2 detectou a inclusão indevida de 250 ms no prazo e recuperou a fronteira aberta. Em duas séries sintéticas, conseguiu manter média, p95 e fração de boas enquanto mudava a distribuição dos atrasos. A limpeza também removia o contêiner antes de o estudante poder investigar uma saída 137.
- A3 provocou e recuperou uma falha de preço. Uma conferência que ignorava o código do produto passou nos exemplos antigos. A inversão da página trocava também os preços. Essa leitura identificou de forma independente o problema da loja errada.

## Nova passagem técnica

A conferência agora parte do mesmo terceiro produto e altera um campo por vez. O roteiro de carga combina o total da segunda loja com a quantidade de suas buscas fora do prazo. Em caso de falha, a rotina de limpeza tenta registrar o estado, o código de saída e o indicador de falta de memória antes de remover a bancada. Os três revisores conferiram as mudanças.

Troquei apenas os tempos medidos por tempos sintéticos na cópia de prova. Os cinco atrasos de 1.200 ms foram para a loja 1, com as outras 45 buscas em 20 ms. A média de 138 ms, o p95 de 1.200 ms e 90% de boas satisfariam a condição anterior. O roteiro rejeitou o cenário porque nenhuma das buscas da loja 2 havia atrasado. Registrou o estado da API ainda em execução antes da limpeza.

A prova separada de retomada identificou uma diferença em `carga/busca.js` quando a correção já estava no projeto de trabalho e o texto ainda era o da primeira turma. O extrator interrompeu a cópia. Repeti a prova em um diretório fixo com a edição e a referência alinhadas.

Na etapa 7, os três testes de recursos passaram. Uma segunda extração recusou o diretório já existente. A cópia guardada continuou intacta e a sequência não voltou a entrar nela. A prova usou o SDK da bancada, com o diretório de trabalho transferido para uma pasta temporária. Depois do caso sintético, o ensaio de rede real registrou cinco atrasos na segunda loja e zero na primeira. Não houve atraso nas três janelas seguintes.

## Segunda leitura e diagnóstico por loja

A segunda turma recebeu as páginas `6fd05f0c2213`. Cada estudante reconstruiu os 39 arquivos e as 51 substituições em pasta própria a partir do sumário. As entregas preservadas conferiram com a referência dessa rodada e passaram individualmente nos 44 casos. A receita acumulada percorreu os 13 capítulos e detectou 20 alterações deliberadas, incluindo a substituição do código do produto pela posição.

- B1 manteve o preço correto, alterou apenas a revisão do segundo produto e recuperou a página ao restaurar o valor. A montagem não exigiu completar passos por conta própria.
- B2 mostrou que uma resposta com preço errado gerava o mesmo resumo geral quando a loja afetada mudava. O critério já recusava a carga. Faltava localizar a loja no resumo.
- B3 trocou preços sem mudar a soma e confirmou a recusa da página. Também encontrou uma divergência entre os capítulos 3 e 6. A falha de estoque aparecia na busca, mas o intervalo da chamada que falhou ficava sem indicação de erro.

## Repetição das provas técnicas

A medição em k6 passou a calcular as taxas de conteúdo correto e de buscas boas para cada loja. Fiz duas variações em cópias do gerador, com duração controlada de 20 ms e um centavo a mais no terceiro produto de uma resposta. Ambas tiveram 98% de boas e foram rejeitadas. A taxa da loja afetada indicou 4/5 no primeiro incidente e 44/45 no segundo. Depois de restaurar a medição, as quatro janelas do plantão, sem alterações artificiais no gerador, voltaram a produzir os perfis previstos. O recuo, a correção e a restauração terminaram com todos os preços e prazos corretos.

Usei a mesma exceção com e sem cancelamento solicitado pelo cliente. Na versão anterior, `LocalizaFalha` esperou `Error` no estoque e encontrou `Unset` no cenário sem desistência. A função `Sinais.Etapa` agora mede as operações de banco e de estoque. Ela indica o tipo da exceção e o erro antes de propagá-la. No cancelamento solicitado, conserva o estado padrão. O teste observa o intervalo do estoque e o da busca que o contém. Os 46 casos passaram. A revisão técnica conferiu as medições, o tratamento de falha e a liberação da conexão. Corrigi as contagens atuais no manual, preservando os resultados históricos de 17 de dezembro.

## Terceira leitura

O exercício de rastreamento mudou o programa a partir do sexto capítulo. Três estudantes novos receberam a edição `21e3072a4be1` sem as tentativas anteriores. Recomeçaram no sumário. Cada tentativa reconstruiu os mesmos 39 arquivos, com 52 substituições. O conteúdo coincidiu integralmente. C3 também deu permissão de execução a `scripts/rede.sh`, que o atalho invoca por Bash. Preservei a diferença de modo. As três montagens passaram nos 46 casos. A validação dos 13 estados identificou os 21 defeitos introduzidos deliberadamente.

- C1 verificou a ajuda e os argumentos dos scripts e trocou duas revisões. A conferência recusou a troca e aceitou a página restaurada.
- C2 trocou dois preços mantendo o total e o p95. O indicador baixou para 98%. A leitura encontrou três ocorrências de `OpenConnectionAsync` que podiam confundir quem tentasse resolver o desafio da fila de conexões.
- C3 confirmou a ambiguidade e introduziu uma consulta ao estoque da loja 1 apenas no modo em lote. Mesmo com os produtos corretos, esse erro levaria a 50 viagens em vez de cinco no exercício sem cache.

O desafio agora nomeia `src/Api/Catalogo.cs` e a chamada de `Ler` que deve perder temporariamente o token, preservando as duas reservas de vaga nos testes. A prova de lote verifica os preços e a ausência de chamadas e intervalos de estoque da primeira loja antes de limpar o registro e medir a segunda. Os três revisores técnicos confirmaram o ajuste. Na releitura, os três estudantes localizaram a chamada de cancelamento sem ambiguidade. A única mudança de código nas três cópias foi em `tests/Checks/LoteTests.cs`. O último texto (`58228f65b896`) manteve as 52 substituições e os 39 arquivos.

A primeira alteração simulada desviou a loja 1 para o estoque do teste e mudou também os produtos. Refiz a experiência mantendo intacta a página e acrescentando uma única chamada ao estoque no modo em lote. A prova anterior passou. A nova encontrou uma chamada onde esperava zero. Com o código correto, as três releituras passaram nos 46 casos cada.

Repeti os oito estados afetados, das aulas 6 a 13. Todos passaram com as contagens previstas, de 25 a 46. As três falhas provocadas na aula 6 e a perda do cancelamento na 7 foram detectadas. As cinco etapas anteriores permaneceram idênticas. A releitura não apontou outra pendência relevante.

A montagem foi feita por agentes em ambiente local, com transcrição assistida por scripts. A figura da aula 7 não fez parte da entrada de texto. O destino local existe e a sequência de ocupação da vaga pôde ser seguida pelo texto. Não houve leitura-piloto humana, envio externo ou implantação.
