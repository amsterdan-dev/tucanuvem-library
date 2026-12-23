# Circula e Sonda · terceira rodada de revisão

Em 23/12/2026, três agentes independentes examinaram os dois livros em português e seus projetos. Cada um trabalhou com uma perspectiva e sem consultar os outros pareceres. A base foi a revisão `0cf7598` do acervo e o leitor `8c256b6`. O autor inicialmente pediu para conhecer o resultado antes de publicar. Depois autorizou a entrega. A revisão técnica ficou registrada em `3b53d2c`.

A [auditoria anterior](auditoria-circula-sonda.md) registrou as duas primeiras rodadas. Nesta, o iniciante tentou usar uma pasta limpa e interpretar as instruções. O professor variou os exercícios. O engenheiro introduziu defeitos em cópias descartáveis e procurou testes que ainda passavam. Um teste que aceitou um defeito simulado indica uma lacuna na prova. Não há evidência de que o defeito simulado ocorresse nas versões em uso.

## C# para Backends · [Circula](../../books/csharp/circula/project/README.md)

| Perspectiva e aula | O que aconteceu | Como conferir a correção |
| --- | --- | --- |
| Iniciante · [02b](../../books/csharp/circula/pt-br/02b%20-%20Texto%20e%20decisoes.md) | Repetir o separador `--` depois de `./m cli` entregava dois argumentos ao programa. | O exercício agora dá as duas chamadas completas. Compare a quantidade cercada de espaços com `1,0` e confira o código de saída. |
| Iniciante · [06](../../books/csharp/circula/pt-br/06%20-%20Arquivos%20e%20async.md) | Um arquivo UTF-16 truncado com a marca `FF FE` passou com código zero e um título corrompido. | A CLI identifica a marca e escolhe um decodificador estrito. Um lote inválido sai com código 2 e sem títulos. O exercício recupera `Pão` ao repor o byte perdido. O ensaio cobre arquivos curtos e truncamento em UTF-8, UTF-16 e UTF-32, incluindo as duas ordens nos dois últimos. |
| Iniciante · [15](../../books/csharp/circula/pt-br/15%20-%20Integracao%20de%20ponta%20a%20ponta.md) | O serviço de teste ignorava o usuário e o grupo configurados na primeira aula. Uma pasta privada podia ficar ilegível. | `compose.test.yaml` repete a escolha de `dev`. Com os dois valores em 1001, conferimos `1001:1001` na configuração resolvida do Compose. |
| Professor · [07](../../books/csharp/circula/pt-br/07%20-%20Testes%20de%20dominio.md) e [13](../../books/csharp/circula/pt-br/13%20-%20Transacoes%20e%20concorrencia.md) | Tirar a conversão para UTC deixava os 16 testes anteriores verdes. | Um sétimo caso de domínio verifica os instantes e os deslocamentos de dois balcões. A retirada às 9h em −03 e a devolução às 8h30 em −04 duram 30 minutos. O novo total é 17 casos. |
| Professor · [12](../../books/csharp/circula/pt-br/12%20-%20Consultas%20e%20paginacao.md) | O exercício repetia a mesma inserção da demonstração. | A nova tarefa exclui a primeira ficha. Pular duas linhas agora omite a 30. Retomar pela última chave entrega 30 e 40. |
| Professor · [18](../../books/csharp/circula/pt-br/18%20-%20Guia%20de%20estudo%20e%20referencias.md) | A última tarefa repetia a devolução já resolvida no teste de integração. | O aluno precisa decidir se pode reenviar a retirada depois de perder a resposta. Com a primeira retirada aberta, há conflito. Depois da devolução, o mesmo POST pode criar outro recibo. |
| Engenheiro · [15](../../books/csharp/circula/pt-br/15%20-%20Integracao%20de%20ponta%20a%20ponta.md) | Recusar inclusive o limite válido de 200 unidades UTF-16 passava. | O ensaio cadastra 100 📚, confere o título pela outra API e exige recusa para o título com mais uma unidade. |
| Engenheiro · [15](../../books/csharp/circula/pt-br/15%20-%20Integracao%20de%20ponta%20a%20ponta.md) | A prova aceitava conflito ao tentar emprestar um exemplar ausente. | O POST com credencial de escrita e código válido deve devolver 404. O exemplar emprestado continua exigindo 409. |

## Redes de computadores e HTTP para quem desenvolve APIs · [Sonda](../../books/csharp/sonda/project/README.md)

| Perspectiva e aula | O que aconteceu | Como conferir a correção |
| --- | --- | --- |
| Iniciante · [01](../../books/csharp/sonda/pt-br/01%20-%20A%20p%C3%A1gina%20abriu.%20Cad%C3%AA%20o%20livro.md) | Contar respostas escondia um pedido adicional interrompido. | A prova do Chromium compara a lista de pedidos iniciados e a lista de respostas até a leitura da tela. |
| Iniciante · [10](../../books/csharp/sonda/pt-br/10%20-%20A%20resposta%20veio%20de%20onde.md), [11](../../books/csharp/sonda/pt-br/11%20-%20A%20ficha%20de%20ontem.md) e [13](../../books/csharp/sonda/pt-br/13%20-%20Funciona%20no%20curl%20e%20falha%20na%20tela.md) | Três desafios pediam para quebrar testes antes de montá-los. O quiosque ainda podia exibir o HTML antigo. | O leitor começa com uma execução bem-sucedida. Os capítulos distinguem o teste reiniciado a cada comando do servidor que precisa de `./m up` após edição e restauração. |
| Iniciante · [14](../../books/csharp/sonda/pt-br/14%20-%20Os%20rel%C3%B3gios%20da%20Sonda.md) | A cópia limpa não tinha a raiz de confiança. A medição podia parar ao abrir `raiz.pem`. | O exercício sobe a Feira em projeto e porta próprios e confirma a consulta da ficha 42 antes de tirar a observação do DNS. |
| Professor · [08](../../books/csharp/sonda/pt-br/08%20-%20Posso%20enviar%20de%20novo.md) | Havia dois PATCHs possíveis no enunciado. | Identificamos a chamada pelo corpo e pela posição. Antes da exclusão, o PUT desliga o aviso e retorna 204. Depois dela, recria o item e retorna 201. |
| Professor · [11](../../books/csharp/sonda/pt-br/11%20-%20A%20ficha%20de%20ontem.md) | A prova preenchia o cache dos dois idiomas, enquanto a abertura descrevia só um desatualizado. | O segundo mural guarda apenas o português antes da edição. O aluno confronta títulos, marcas de execução e etiquetas das duas variantes. |
| Professor · [15](../../books/csharp/sonda/pt-br/15%20-%20O%20plant%C3%A3o%20de%20abertura.md) | Um 302 seguido de um HTML sem relação podia explicar uma rota errada. | A trilha vincula o pedido à sua origem por [`redirectedFrom()`](https://playwright.dev/docs/api/class-request#request-redirected-from). O teste rejeita uma visita independente e exige o redirecionamento real. |
| Engenheiro · [08](../../books/csharp/sonda/pt-br/08%20-%20Posso%20enviar%20de%20novo.md) | O segundo PUT corrigia a gravação errada do primeiro antes da leitura. | Um GET e a contagem conferem a criação antes da repetição. A chave errada já provoca 404 no primeiro GET. O exercício e o resultado esperado foram ajustados juntos. |
| Engenheiro · [11](../../books/csharp/sonda/pt-br/11%20-%20A%20ficha%20de%20ontem.md) | Um 404 vazio em inglês podia passar porque diferia da cópia em português. | Em cada idioma a prova exige 200, o título correto e uma marca presente. Visitas alternadas verificam o reuso da variante certa. |

## Evidências e limites

A revisão usou o SDK 10.0.405 e o runtime .NET 10.0.16 das imagens da coleção. As dependências, a ordem de leitura e os endereços das aulas foram preservados. A consulta ao índice oficial de versões e a verificação local de travas foram executadas separadamente dos laboratórios. Para repetir em uma cópia limpa, siga a [validação por projeto](../validacao.md) e os comandos adicionais no guia do Sonda.

| Prova | Resultado observado |
| --- | --- |
| Circula em Docker | 20 etapas, 37 arquivos ensinados iguais à referência, 7 testes de domínio e 10 de aplicação. Duas rodadas de integração com PostgreSQL 18.7 e duas instâncias. Em cada rodada, três retiradas, duas ativas após a repetição e zero no fim. |
| Três regressões deliberadas no Circula | O teste de UTC detectou −03 no lugar de zero. A integração recusou 400 no cadastro válido e 409 no empréstimo do exemplar inexistente. |
| Sonda em Docker | 15 capítulos, 39 arquivos ensinados iguais à referência, Chromium, nove exercícios de falha e recuperação e prova separada de HTTP/3 na origem. |
| Quatro regressões deliberadas no Sonda | Foram detectados o aviso indevidamente ligado na criação, o 404 na variante inglesa, a mensagem oculta do quiosque e um pedido extra abortado. |
| Leitor | A compilação e os 50 testes passaram. Os 14 capítulos modificados abriram no Chromium em tema claro a 390 px e em tema escuro a 1280 px sem transbordamento da página. |
| Acervo | Conferência editorial, direitos e versões. A repetição dos 14 testes do catálogo diretamente no clone local contou 34 edições, 623 páginas, 2.732 links internos e 226 recursos. |

A pasta do clone local passou a se chamar `tucanuvem-library` durante a revisão. No leitor, para usar essa disposição sem alterar configurações globais, execute `BIBLIOTECA_DIR="$PWD/../tucanuvem-library/books" npm run dev`. Os ensaios em Docker usaram redes temporárias com faixas explícitas porque o conjunto automático de sub-redes estava esgotado.

As impressões abaixo seguem o [método do primeiro parecer](auditoria-circula-sonda.md#identificação-e-alcance), aplicado somente aos arquivos de cada obra.

| Livro | Arquivos | SHA-256 |
| --- | ---: | --- |
| Circula | 89 | `7fe80f3dacc4d6c6f7e66b895249ab925e39a11fbd785e01cb300186c1447d4f` |
| Sonda | 65 | `91057346a3d13afae1faf0b53a3f2563cd2c74150eb73f5ac73aa6b6485d271b` |

Não houve leitura-piloto humana. A avaliação de três perspectivas e a reconstrução pelos verificadores têm objetivos diferentes das [duas rodadas de estudantes](montagem.md#regra-permanente-de-reconstrução) para liberação de uma edição alterada. O parecer complementar abaixo registra a confirmação da edição autorizada.


## Reconstrução para publicação

O lote em português parte de `3b53d2c` e incorpora a mudança de nome para Tucanuvem. O leitor de referência é `1ca9f5f`. Em Sonda, mudou o caminho local no README depois do cálculo acima. Em Pátio, mudaram o rótulo de controle dos contêineres, as páginas e o pacote. As pastas `project/` ficam fora do volume do leitor.

Seis agentes recomeçaram em pastas separadas a partir de todas as páginas de cada livro, sem acesso ao projeto pronto nem aos relatos dos colegas. A rodada B começou após o confronto da A. Os identificadores abaixo seguem o formato `livro_<projeto>_<rodada>`. Os agentes extraíram blocos de arquivo, interpretaram as substituições e geraram os artefatos das ferramentas. O primeiro obstáculo comum foi obter acesso ao Docker da bancada. Os ensaios em contêineres usaram dados descartáveis.

| Obra | Rodada A | Rodada B | Confronto com a referência |
| --- | --- | --- | --- |
| Circula | `livro_circula_a` montou os projetos e guardou o modelo anterior ao índice. A CLI importou o lote válido e recusou integralmente o título de 201 caracteres na linha 3. Na cópia, após restaurar as dependências, foram geradas as duas migrations. O EF confirmou o modelo final e os sete testes do domínio passaram. | `livro_circula_b` reconstruiu os sete projetos, repetiu a falha e a recuperação na CLI, gerou as migrations em ordem e confirmou os 17 testes de domínio e aplicação. A reaplicação do SQL no PostgreSQL manteve duas migrations. A devolução repetida não encerrou a retirada seguinte. | Os 37 arquivos ensinados coincidiram em bytes nas duas tentativas. O atalho `m` é executável. Os alunos deixaram `smoke.sh` e `integracao.sh` com modo 0644. Ambos são chamados via `bash` no capítulo 15. Os nomes datados gerados pelo EF ficam fora da comparação literal. |
| Sonda | `livro_sonda_a` reproduziu a leitura curta que termina com código 1 e a recuperação com TCP e UDP. | `livro_sonda_b` trocou o byte 2A por 2B, obteve o código 14 e voltou a zero ao corrigir o byte. | Em cada rodada, as 34 substituições deram uma única correspondência e os 39 arquivos e modos de execução coincidiram. Em cópias das duas entregas, as provas de métodos e cache passaram com o servidor Feira e Chromium. O segundo mural passou de 200 a 304 e a 200 com a nova variante. |
| Pátio | `livro_patio_a` transcreveu as montagens A a G, separou o caderno e verificou que o modelo original passa e a publicação indevida do PostgreSQL é recusada. | `livro_patio_b` confirmou a recusa da porta 5432, as permissões de escrita por aplicação e as restrições de acesso cruzado no PostgreSQL descartável. | Os 83 arquivos transcritos e a trava npm gerada em cada rodada coincidiram com o pacote em bytes e permissão de execução. São 19 executáveis. O validador do projeto conferiu os 84 arquivos com a referência. |

A prova individual cobre a montagem e os exercícios citados. As integrações completas ficam a cargo das bancadas dos projetos. O teste isolado de Sonda usou loopback. As provas dos avaliadores não incluem a recuperação completa do Pátio nem uma leitura-piloto humana.

### Outros arquivos da mesma entrega

- Em Escala e Radar, a alteração se limita ao nome da pasta do clone no README. Em MyMeetings, muda a identidade fictícia de um participante do teste. Nenhum dos três muda o percurso das aulas.
- No estudo histórico eShopOnWeb, a amostra do capítulo 5 passou a usar `Tucanuvem Lab` na criação, filtro e limpeza. Conferimos a mesma substituição nos quatro anexos afetados, preservando os demais arquivos, caminhos e permissões. O caminho de teste do socket inexistente continua a simular ausência do Docker. O verificador dos estudos com anexos reconstruiu os manifestos de eShopOnWeb e MyMeetings.
- O inventário de direitos, as 34 capas, as 16 montagens editoriais e os 51 testes do leitor passaram. Os 14 capítulos revisados abriram no Chromium a 390 e 1280 px. Na simulação da Railway, o volume voltou a servir os 34 livros depois da interrupção e da reinicialização.
