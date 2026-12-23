# Auditoria dos projetos Circula e Sonda

Revisão local de 23/12/2026 dos dois primeiros títulos da [ordem de leitura](https://github.com/caranguejo-mg/tucanuvem/blob/84ee85681b292930b9f79c5d78b11ad8055bc614/docs/ordem-de-leitura.md). O foco foi descobrir o que um aluno consegue montar pelas páginas e o que um teste aprovado ainda pode esconder. Mantivemos o currículo, o SDK e as dependências de cada livro.

## Como foram feitas as 12 avaliações

Usei a edição em português do acervo `34a0776` e o leitor `84ee856`. Em cada rodada três agentes receberam somente as páginas de cada livro, uma pasta vazia por projeto e acesso ao Docker. Cada agente fez os dois percursos. A segunda turma começou após as primeiras correções, sem os pareceres da primeira. As 12 avaliações vieram de seis agentes diferentes. Não houve leitura-piloto humana.

Cada avaliador escreveu seu próprio roteiro de transcrição para os blocos de arquivo. Os exercícios e as substituições exigiram decisões de leitura. No Circula o SDK gerou os modelos de projeto e o EF gerou as migrações. As provas individuais cobriram partes diferentes do curso. A conferência da edição completa ficou a cargo da coordenação.

| Rodada e leitor | Circula | Sonda |
| --- | --- | --- |
| A1 | Reproduziu o título corrompido, testou a API em memória e verificou o modelo. | Mostrou que o teste aceitava PUT sem gravação e que o navegador reutilizava até uma resposta pública. |
| A2 | Mostrou a aceitação de bytes inválidos, examinou o hífen como código e apontou a falta de conferência do recibo. | Observou JSON com peso zero e aceitação de tipos incorretos pelo plantão no Chromium. |
| A3 | Demonstrou que cortar em milissegundos ainda passava no teste antigo. | Retirou a espera do servidor e o ensaio de HTTP/2 continuou passando. Identificou a lacuna do PUT. |
| B1 | Conferiu a montagem e indicou a retomada do servidor, o relógio da devolução e o recibo ausente. | Indicou a primeira atualização por PATCH, a visibilidade do quiosque, a falta de ID na medição e os códigos de saída. |
| B2 | Confirmou os limites de texto e a marca UTF-16. Pediu casos de datas, título inválido, permissão do recibo e retomada das aulas. | Conferiu falhas e recuperação de rede. Indicou a ajuda da CLI, as variantes de cache, a renovação da conexão, os redirecionamentos e a porta 8082. |
| B3 | Reproduziu a importação com marca e propôs conferir o primeiro efeito da devolução e o relógio atrasado. | Destacou o identificador repetido na borda, a primeira resposta do PATCH e a distinção entre bloqueio no navegador e porta fechada. |

### Comparação das tentativas

- As 21 páginas do Circula produziram 37 arquivos ensinados. Na primeira turma, cada tentativa diferiu apenas por uma linha em branco no `Program.cs` da API. O capítulo 16 passou a indicar os dois pontos de inserção. As três tentativas seguintes coincidiram nos 37 arquivos. Os cinco arquivos de migração e modelo por tentativa coincidiram após descontar o horário gerado no nome e no identificador, a marca inicial e as quebras de linha nas extremidades. Em B2 esses arquivos ficaram na cópia do ensaio do EF.
- As 16 páginas do Sonda produziram 39 arquivos. Nas seis tentativas, todos os 39 coincidiram com a versão daquela turma. O atalho `m` tinha permissão de execução nos 12 projetos.
- As entradas das turmas A e B podem ser distinguidas pelos prefixos SHA-256 das páginas Markdown concatenadas em ordem de nome. Circula usou `9247ec4bf48a39` e `af342ecbebaf20`. Sonda usou `4ccc879a16de83` e `c5bf1582c04171`.
- Duas sessões terminaram antes da mensagem de encerramento. Os seis pareceres da segunda rodada e as seis árvores já estavam gravados. A coordenação conferiu cópias das entregas com a CLI e a API da Feira em Docker sem rede. Depois dos ajustes da turma B, repetiu os três roteiros dessa turma com as páginas finais em diretórios vazios. As três transcrições reproduziram, byte por byte, os 37 e os 39 arquivos finais. Essa repetição é uma verificação automatizada adicional.

## 1. C# para Backends — Circula

[Sumário](../../books/csharp/circula/pt-br/Sumário.md) · [Projeto e comandos](../../books/csharp/circula/project/README.md)

| Aula | O que podia passar despercebido | Mudança e resultado esperado |
| --- | --- | --- |
| 2B, 11, 12 e 16 | Confusão entre quantidade inválida e saldo insuficiente, segundo cadastro na retomada e dois processos na mesma porta. | A aula distingue os códigos 2 e 1, indica de qual linha retomar o empréstimo e separa o reinício manual da recompilação com `watch`. Há indicações de espaçamento no host final. |
| 6 | A CLI devolvia sucesso e trocava um byte inválido por `�`. | A leitura de UTF-8 agora interrompe o lote com código 2, diagnóstico em stderr e nenhum título em stdout. Com os bytes corrigidos, aparecem os dois títulos, inclusive `Pão`. O exercício mostra também que o leitor reconhece uma marca UTF-16. |
| 7 | Uma devolução no mesmo instante podia ser rejeitada por engano. Uma repetição com relógio anterior podia lançar exceção. | A data igual é aceita. Depois de encerrar o empréstimo, uma repetição mantém a primeira data. Inverter a ordem das verificações ou proibir a igualdade faz o teste correspondente falhar. |
| 9A, 9B e 15 | Um título curto com caractere nulo recebia orientação incompleta. A disputa manual perdia a identificação do vencedor. | A mensagem explica o caractere nulo e o limite após aparar. Os testes enviam também `null` e 201 unidades UTF-16. O exercício preserva os cabeçalhos para consultar e devolver o empréstimo correto. |
| 9B e 13 | Um único código inválido deixava várias fronteiras sem prova. | Há casos para nulo, vazio, espaços, caracteres inválidos e 31 posições. Uma e 30 posições continuam válidas após aparar. O livro esclarece que o hífen sozinho cabe na regra de formato. A consulta a um cadastro de leitores está fora desta etapa. |
| 13 | O relógio redondo escondia perda de precisão. A devolução não tinha observação do identificador repassado. | O relógio fornece 12.347 ticks além do segundo. A aplicação deve guardar 12.340. O corte indevido para 10.000 e a troca do identificador da devolução foram detectados em cópias de ensaio. |
| 15 | A disputa ainda passava com `Location` apontando para o exemplar. Era possível comparar a devolução com um recibo já alterado. | A prova cruza o endereço com o ID do recibo vencedor e confirma que apenas `returnedAt` muda. Verifica 401 sem token, 404 em leitura e devolução inexistentes, paginação e rejeição do mesmo endereço com ou sem barra final. |

**Como repetir a falha mais importante.** Em uma cópia do [endpoint](../../books/csharp/circula/project/src/Circula.Api/Endpoints.cs), use `loan.BookId` no caminho do recibo em vez de `loan.Id`. Rode `./m test integration` dentro do projeto. A versão antiga aceitava a disputa. Agora o [teste de integração](../../books/csharp/circula/project/scripts/smoke.sh) informa que `Location` deve apontar para o recibo vencedor. Restaure o ID, repita e confira as duas rodadas.

**Resultado local.** Passaram as 20 etapas de montagem, seis casos de domínio e dez de aplicação. A edição inicial tinha sete casos no total. O ensaio com PostgreSQL 18.7 e duas instâncias verificou as migrações, a autorização, o OpenAPI e duas rodadas com exemplares do mesmo título. Em cada rodada houve três recibos, dois empréstimos em aberto na primeira conferência e nenhum ao final. Uma retirada concorrente rejeitada pelo índice é esperada no cenário que produz 201 e 409.

## 2. Redes de computadores e HTTP para quem desenvolve APIs — Sonda

[Sumário](../../books/csharp/sonda/pt-br/Sumário.md) · [Projeto e comandos](../../books/csharp/sonda/project/README.md)

| Aula | O que podia passar despercebido | Mudança e resultado esperado |
| --- | --- | --- |
| 6 a 15 | A orientação para argumentos incorretos omitia comandos já estudados. | A ajuda acompanha a entrada de TLS, bytes, versões e medição até a apresentação compacta da última aula. |
| 8 | Dois PUTs iguais passavam mesmo sem gravar. Um segundo PATCH correto escondia a primeira tentativa sem efeito. | A prova alterna os valores e consulta o item após cada atualização. Confere as chaves do POST, os endereços, os seis métodos anunciados e a ausência do registro após DELETE. |
| 8 e 9 | Dois valores de `avisar` na mesma mensagem deixavam o último prevalecer. | As rotas mínimas recusam propriedades repetidas. Cinco pedidos inválidos preservam a escolha anterior. A aula diferencia a configuração dessas rotas da configuração MVC. |
| 9 | O teste de XML exclusivo podia induzir a uma conclusão geral sobre prioridades. | O ensaio mostra que XML sozinho recebeu 406, enquanto a combinação com JSON de peso zero ainda recebeu 200 em JSON nesta bancada. O cliente precisa examinar o tipo recebido. |
| 10 | Consumir o registro na origem escondia o reuso de um identificador de visita. | Um conjunto de IDs no cliente detecta `X-Visita` repetido mesmo depois da exclusão do registro anterior. |
| 11 | O navegador reutilizava uma cópia sob as duas políticas de cache. Repetir a mesma etiqueta não provava a comparação fraca. | Duas leituras pelo Node verificam `private` e marcas distintas. Os ensaios incluem etiqueta sem o prefixo fraco, lista, curinga, troca de idioma e corpo vazio no 304. |
| 12 | A conexão compartilhada passava no teste mesmo com a espera desligada. | Um pedido isolado precisa receber 409 antes do par em HTTP/2. Na renovação, as duas leituras devem informar HTTP/1.1 e conexões distintas. |
| 13 e 15 | Um texto no HTML podia estar oculto. Um erro de rede podia ser atribuído a CORS sem confirmar o servidor. | O Chromium verifica visibilidade. No plantão, o Node confirma que a porta 8082 realmente entrega a ficha 42 sem a permissão de leitura para a origem testada. |
| 14 | Duas identificações ausentes podiam ser tratadas como iguais. Um redirecionamento podia esconder a resposta original. | Sem identificação, a conexão fica indisponível no relatório. Com redirecionamento, a medição mostra o 302 e encerra com 24. O destino original volta a responder 404 para 43 e 200 para 42. |
| 15 | Um título correto com `text/plain` ou `application/jsonp` podia ser aceito como recuperação. | A verificação individual e a prova em lote exigem o título visível, a URL correta, status 200 e tipo JSON exato, admitindo parâmetros. O texto distingue o caso ainda defeituoso, saída 25, da falha de asserção, saída 1. |

**Como repetir a falha mais importante.** Em uma cópia de [Interesses.cs](../../books/csharp/sonda/project/Feira/Interesses.cs), retire apenas a atribuição `itens[chave] = pedido;` no PUT. Rode `./m up` e `./m metodos`. A resposta 204 ainda chega, mas o GET seguinte acusa que a escolha não mudou. Restaure a linha e repita os dois comandos. A lista deve terminar vazia.

**Resultado local.** Os 15 capítulos passaram. O ensaio usou serviços separados no Compose e incluiu as duas pontas da conexão, DNS com BIND, TCP, UDP, TLS, HTTP, Chromium, cache e os três incidentes do plantão. Os nove exercícios complementares dos capítulos 6 a 14 reproduziram o desvio esperado e voltaram a passar após a restauração. A prova isolada de HTTP/3 mostrou HTTP/1.1 no cliente e HTTP/3.0 na origem.

## Como conferir a revisão

A partir da raiz do acervo, com a cópia do leitor ao lado, execute os comandos abaixo. A conferência dos projetos requer Docker e Compose. No ambiente desta auditoria foi preciso usar sub-redes locais distintas, pois o Docker já tinha esgotado o conjunto automático. A configuração temporária não integra os projetos.

```bash
node .github/editorial.mjs
node .github/modernidade.mjs
bash .github/validar-livro.sh circula
bash .github/validar-livro.sh sonda
npm --prefix ../tucanuvem run check
```

Para repetir os nove exercícios e a prova de HTTP/3, consulte as seções de ensaio no [README do Sonda](../../books/csharp/sonda/project/README.md#exercícios-complementares). O verificador editorial conferiu o inventário, os sumários e os links dos dois títulos. A compilação do leitor e os 49 testes passaram. A conferência de versões e travas NuGet foi local.

### Identificação e alcance

Cada impressão abaixo é o SHA-256 da sequência de arquivos versionados do livro, ordenados pelo caminho relativo à raiz do acervo. Para cada arquivo entram o caminho em UTF-8, um byte zero e o SHA-256 binário do conteúdo da cópia de trabalho. O relatório e as notas da revisão ficam fora dessa contagem.

| Edição local | Arquivos | SHA-256 |
| --- | ---: | --- |
| Circula | 89 | `0211b70620e80a14075157536b26ddaf975a53d3f2bd1f18924231b922f7b47f` |
| Sonda | 65 | `39cafa7bd5ee1fcbb83284ce4e90885392c72c6674a1a8175fe605978988c7ea` |

**Decisão.** A revisão local dos dois projetos está concluída. Os exemplos foram testados com dados de laboratório, sem contas reais. A integração do Circula usou tokens de desenvolvimento. Um provedor OIDC externo e uma entrega na Railway ficaram fora desta verificação. As versões públicas continuam sujeitas ao fluxo de publicação do acervo.
