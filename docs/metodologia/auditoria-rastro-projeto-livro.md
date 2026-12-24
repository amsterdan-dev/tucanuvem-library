# (34/34) Rastro · Sistemas intensivos em dados com ASP.NET Core

A revisão partiu de `7f0fc30` pelo [projeto](../../books/csharp/rastro/project/README.md), antes de passar à [edição em português](../../books/csharp/rastro/pt-br/Sum%C3%A1rio.md). O laboratório usa dados fictícios em PostgreSQL e distingue as leituras de sensores dos avisos do portão. A referência original produziu 40 controles, 40 divergências previstas, 40 recuperações e 40 resultados integrados.

## Projeto, primeira fase

O primeiro trio examinou a admissão dos dados, os modelos e as provas de concorrência, recuperação e integração. A consulta da aula 7 explicava um plano e outra consulta ordenava os identificadores para a comparação. Inverti apenas a primeira ordem em cópia temporária. A prova anterior aceitou `6`. O ensaio novo repete o texto SQL estudado e lê a sequência devolvida pelo banco, confrontando-a com os identificadores previstos pelo gerador. A inversão foi detectada. Depois de restaurar a direção, a prova conferiu seis registros no controle e doze na variação.

A entrada agora rejeita o caractere nulo no identificador da leitura, no ponto e no identificador do aviso. Ao retirar essa condição da cópia, as provas 2 e 37 falharam no controle de entrada. A retomada confirmou as respostas esperadas. No exercício de distribuição, as doze chaves de A a L atendem à regra de carga e preservam as contagens por fragmento. Com o executor de código simulado, a verificação integral antes aceitava 39 aulas. Agora para com código 3 se a última faltar. São exigidas também as 40 classes na ordem numérica.

## Projeto, segunda fase

Três revisores independentes conferiram o projeto corrigido, as operações sobre pendências, o desempate de fontes e as garantias das provas. Nenhum indicou outra correção relevante. Na aula 38 a divergência decorre da mudança do ponto enviado, com um controle independente para o empate. A instrução de retomada informa a partir de quando uma leitura passa a gerar trabalho pendente. A aula 39 ensina retenção em um recorte controlado, sem simular retenção concorrente com reenvios no servidor persistente.

Repeti a receita editorial com as alterações do projeto e conferi a ordem e os valores das 160 observações em relação à primeira execução. Os sinais previstos foram preservados. Atualizei em seguida a montagem, os usos do nome da bancada nas duas janelas, o vínculo entre os exemplos e a API, o anexo e seu inventário.

## Livro, primeira fase

Os três agentes começaram com as 42 páginas, sem a solução ou o pacote. Reproduziram os 62 arquivos, inclusive os dez diagramas editáveis, a trava sem quebra final e o script executável. No SDK, os estudantes conferiram a sintaxe das 42 fontes e exercitaram aulas independentes do banco. A comparação das árvores congeladas incluiu o conteúdo e os modos de execução.

Retirei o arquivo da aula 9 de uma cópia e pedi a 14 com o compilador simulado. O roteiro original parou com código 3 sem diagnóstico. O revisado indicou que esperava 09 ao encontrar a 10. A reposição permitiu chegar à 14. Na aula 27 coloquei uma tarefa válida antes da tarefa em conflito. O resultado esperado exige que as duas permaneçam na fila e que a tarefa vizinha não tenha efeito parcial. A recuperação deve gravar os dois valores originais e remover as duas pendências. Corrigi também a interpretação de uma resposta zero. Uma tarefa bloqueada pode ficar de fora da seleção. Uma colisão desfaz o lote.

Na aula 40, o texto anterior pedia uma mensagem de escuta que o nível de registro do servidor pode ocultar. A linha de inicialização precede a abertura da porta. A consulta de alerta em uma bancada nova é o primeiro sinal verificável, com HTTP 200 e `sem_dados`.

Na coordenação, as três árvores do primeiro grupo passaram em PostgreSQL pelos trios das aulas 7, 27 e 40, respectivamente, e pelas 40 provas conjuntas em cada montagem. Na terceira, iniciei a API na rede interna. O anúncio de escuta não apareceu. O GET inicial respondeu como previsto.

## Travessia do porto

Usei o corpo fictício de `CX9:3` gerado em uma montagem do [Doca](auditoria-doca-projeto-livro.md). A primeira entrega ao Rastro devolveu 201, o reenvio devolveu 200 e o alerta permaneceu sem dados de temperatura. Chegou uma medição com 92 décimos datada de um dia antes da saída. O mapa manteve `saiu`, o sensor registrou `fila` e o alerta passou a `pendente`. O processamento confirmou uma tarefa e acendeu `alarme`. O mesmo envio de leitura devolveu 200 e o segundo lote devolveu zero. Comparei as duas respostas do resumo horário. A hora UTC correspondeu à leitura, com apenas uma amostra e soma 92.

## Livro, segunda fase

Três agentes novos receberam as páginas atualizadas. Conferi os 62 arquivos de cada tentativa, as permissões e os vínculos da edição. Cada estudante verificou a sintaxe das 42 fontes e dos dois scripts e repetiu os ciclos de 14 aulas sem banco. Os estudantes confirmaram o diagnóstico de aula ausente, a interpretação da reversão do lote e a sequência final de uso da API. Não apontaram lacuna relevante para a reprodução do curso.

A coordenação conferiu em PostgreSQL os três passos da aula 2 na primeira cópia e os da 27 na segunda. Cada uma passou pelas 40 verificações integradas. Na segunda simulei ainda a perda da tarefa vizinha depois de uma colisão. O ensaio recusou essa alteração. Sem a interferência, a recuperação do lote foi confirmada.

Na terceira cópia rodei `bash montar validar` com todas as fontes. A sessão de acompanhamento terminou com código 143 durante a execução. O processo separado continuou, concluiu a verificação do livro e registrou a comparação dos 160 resultados. Repeti a conferência diretamente no arquivo de saída. Os 40 controles, 40 erros previstos, 40 recuperações e 40 casos integrados conferiram na ordem. O encerramento da bancada foi registrado e uma consulta posterior ao Docker não encontrou recursos do projeto de teste.

Esta é uma revisão por agentes com experimentos locais. As simulações de distribuição não demonstram um sistema real de consenso ou um serviço sob carga de produção. Não houve leitura com estudantes humanos, envio ao GitHub ou operação na Railway.
