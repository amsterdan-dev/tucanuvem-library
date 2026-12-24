# (25/34) Central · Comunicação em tempo real com SignalR, WebSockets e SSE

Parti de `5a35472` para revisar o [projeto](../../books/csharp/central/project/README.md) e depois as 14 aulas da [edição em português](../../books/csharp/central/pt-br/Sumário.md). Central acompanha uma conversa que muda de atendente. A posição pertence à sala e a retomada precisa exibir a frase que faltava.

## Projeto

Três revisores independentes estudaram os transportes, a persistência e a execução das provas. Dois notaram que o aviso de posição duplicada na aula 9 confundia o reenvio com a numeração. No laboratório, o defeito gravou “Oi” nas posições 1 e 2 e “Olá” na 3. Havia três posições diferentes. Corrigi a mensagem para `reenvio com nova chave`, acrescentei a impressão de cada frase e associei a posição de cada recibo ao texto. A ordem de atendimento de duas solicitações distintas pode variar.

Executei a mesma série de variações com o SDK do projeto, Kestrel e PostgreSQL em Docker. Mudei uma condição de cada aula em uma cópia de teste. As cinco passavam na versão anterior e foram recusadas na revisão.

| Aula | Alteração deliberada | O que a nova prova exige |
| --- | --- | --- |
| 1 | Aceitar somente a posição 1 | Reler 2 e 3 depois da lacuna precisa levar o cursor até 3 |
| 2 | Trocar o texto, conservando sala e posição | As mensagens completas devem corresponder à conversa |
| 3 | Deixar de enviar o segundo evento | Depois de liberar a resposta, o cliente deve ler o comentário, a segunda instrução e seu delimitador |
| 5 | Aumentar para 700 o limite de leitura | O eco de 512 bytes deve funcionar e 513 devem provocar o fechamento 1009 |
| 13 | Mostrar um texto diferente depois da reconexão | A tela deve conter a pergunta e a resposta exatas, com a sala e as posições corretas |

A prova de WebSocket usa 256 letras ç em UTF-8. A exclamação extra leva a mensagem a 513 bytes. Os dois fragmentos caberiam separadamente. Verifiquei o eco, o motivo do fechamento e a recuperação. A contraprova original ainda interrompe a leitura da frase no primeiro bloco.

A montagem agora recusa um destino ocupado e exige as aulas 01 a 14. Retirei a última de uma cópia. O manifesto continuou exigindo o arquivo, `montar` e `validar` informaram o nome ausente e a tentativa de montar 15 parou antes da compilação. Três outros revisores examinaram a bancada e os exercícios na segunda fase, sem outra pendência técnica relevante.

## Primeira leitura

A1, A2 e A3 partiram das 16 páginas da versão `1f743958aeb3`. Começaram pelo Sumário e seguiram a Montagem A sem acesso ao pacote. As transcrições dos 12 arquivos de base e dos 14 exemplos coincidiram com a instalação. Os agentes usaram scripts próprios para extrair o texto e reproduziram em Docker a regra da aula 1. A adaptação sem os pacotes de acesso externo ficou no ambiente descartável. Em cada caso o cursor ficou em 1, avançou para 3 na releitura e a versão defeituosa acusou `recibo adiantado` com código 42. A recuperação passou.

- A1 perguntou como experimentar a leitura não incremental sem quebrar as aulas seguintes. Especifiquei a opção de leitura, o prazo esperado e a restauração nas aulas 3, 5 e 6. Indiquei quando consultar as tabelas do exercício 9 antes que a própria recuperação reinicie os dados. Corrigi a passagem da fila em memória para SignalR.
- A2 distinguiu chegada de confirmação. Em conjunto com os demais leitores, apontou o motivo confuso na aula 11. Nos dois caminhos o ouvinte viu um aviso. O que mudou foi a leitura de dois fatos ou apenas um. O teste agora indica `cursor adiantado na réplica`.
- A3 delimitou o alcance do cursor inicial. A aula 1 examina as posições. A comparação dos textos e a separação das salas são retomadas nas etapas seguintes. A aula 4 esclarece que o caso contínuo de inscrição e releitura será trabalhado em SignalR.

As observações da primeira turma resultaram em dois ensaios específicos em Docker.

1. Impedi o sinal de conclusão do terceiro aviso de satisfazer a espera da aula 12. A versão anterior acusou a mesma falha 42 de uma entrada tardia. A nova separa as esperas. Somente a ausência do primeiro aviso no modo defeituoso, com o segundo registro confirmado no diário e a tela ainda em 1, caracteriza a janela na entrada. O atraso posterior passou a produzir a exceção de tempo excedido.
2. Na aula 14, adicionei uma resposta repetida à consulta depois da posição 3. A tela a descartou e o verificador antigo aceitou. Passei a devolver de `Atualizar` o lote lido e a exigir os lotes corretos em A, na reconciliação e depois da repetição de pedido em B. A versão alterada foi recusada. A verificação do primeiro retorno em B continua separada da última consulta.

## Segunda leitura e repetições

B1, B2 e B3 receberam somente as páginas `f63d7fb7ede7`. As três montagens reproduziram os 26 arquivos. Cada leitor refez a prova isolada da primeira aula. Depois eles preservaram as tentativas e reabriram os capítulos alterados, 1, 6, 9 e 14. Uma última releitura ficou restrita à aula 14.

- B1 quis consultar as tabelas no ponto exato em que a repetição ainda estava gravada. Os três leitores perceberam que a orientação anterior aparecia depois da validação. Reordenei a consulta. Depois de `bash montar 09 erro` vi dois “Oi”, de `a` e de `c`. Repetindo a consulta depois de `bash validar 09` encontrei na azul as intenções `a`, `b` e `d` e na verde apenas `a`. A tela do exercício 9 não depende da ordem de chegada de `a` e `b`.
- B2 perguntou por que o primeiro recibo não avançaria com um registro da sala vizinha. Declarei a hipótese da aula 1, com uma só sala na entrada, e indiquei a filtragem da aula 10.
- B3 distinguiu o último item retirado de uma fila fechada da última posição contínua num fluxo com retiradas durante a escrita. A aula 6 ganhou uma sequência para discutir essa diferença.
- Todos identificaram um falso positivo no caminho defeituoso da última aula. Pedi o histórico depois de 3 em vez de 2. Um lote vazio mantinha o mesmo cursor 1 e ainda produzia o código 42. Agora exigimos a terceira mensagem inteira e o cursor 1 nessa primeira volta. O lote vazio produziu erro de controle.
- B3, na primeira releitura, apontou que o cursor 1 impedia comparar a tela depois do ajuste no modo defeituoso. Agora os dois caminhos precisam comprovar a troca de endereço, as negativas de leitura e todas as mensagens finais antes da verificação deliberadamente quebrada. Os três leitores confirmaram a revisão final.

## Evidências de execução

No exercício de leitura do fluxo inteiro da aula 3, a operação foi cancelada antes da primeira entrega. Na aula 5 reduzi o bloco de leitura para três bytes. O eco e o fechamento da mensagem longa continuaram corretos. Na aula 6 acrescentei um quarto registro azul. Vi 1, 2, 3, 4 e a falha 42 da comparação com três. Ao ajustar a expectativa, o ensaio passou. Depois de restaurar o exemplo, vi 1, 2, 3 e sucesso. Na aula 13 a revogação simulada antes da reentrada produziu a recusa prevista. Retirada a alteração, o aviso levou à posição 3.

Troquei na tela o texto da mensagem 2 depois da reconciliação, apenas no modo de erro. A versão anterior aceitou a divergência como falha esperada. A versão corrigida denunciou a frase alterada como erro inesperado de conteúdo.

Nas duas rodadas de montagem executei `bash scripts/validar.sh` na bancada com PostgreSQL. Cada passagem integral resultou em 28 sucessos e 14 contraprovas com o código e o motivo esperados. Nas releituras, só `aulas/14.cs` mudou entre os 26 arquivos. Repeti as provas de integração das aulas 9, 12 e 14, com um banco por tentativa. Consultei as posições e os pedidos nas duas salas, as quatro falas em ordem após a inscrição e as três mensagens da azul e uma da verde na troca de instância.

A versão final tem 16 páginas identificadas por `9ad954c1675a`, prefixo do SHA-256 dos Markdown concatenados em ordem de nome. Comparei os 26 arquivos prometidos por caminho, conteúdo e permissão de execução. Reconstruí o pacote pela lista do projeto, revisei a referência de direitos e conferi 66 destinos locais e a sintaxe dos 33 blocos de terminal.

Os agentes trabalharam como estudantes, com transcrição auxiliada por scripts. A coordenação executou as integrações. As duas instâncias Kestrel compartilham processo e autoridade de sessão simulada. A tela é uma coleção de mensagens em memória. Não houve navegador, balanceador, falha independente de máquinas ou leitura humana. Concluí C sem pendência relevante identificada no escopo. Sem envio ao GitHub ou à Railway.
