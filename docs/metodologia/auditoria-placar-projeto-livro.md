# (24/34) Placar · Redis avançado e sistemas de cache distribuído

A partir de `d2e1c44`, revisei o [projeto](../../books/csharp/placar/project/README.md) e depois a [edição em português](../../books/csharp/placar/pt-br/Sumário.md). O torneio usa um PostgreSQL para os lançamentos e uma instância Redis para o painel.

## Projeto

Três revisores independentes examinaram os casos de classificação, reserva, gravação e reconstrução, além da execução na bancada. Reproduzi os problemas em cópias descartáveis.

| Ensaio | Observação e mudança |
| --- | --- |
| Índice e lista | A aula 3 mostrava o índice crescente mesmo ao inverter o painel. Duna agora tem índice 1 na leitura correta e 0 na invertida. A aula 4 exige a sequência completa de Sol e das oito equipes empatadas. Oito é o tamanho do exemplo. |
| Troca com prazo | Na aula 7, omitir a escrita deixava a expiração idêntica e a prova aceitava. Agora a mesma omissão falha porque a leitura também exige `corrigido`. |
| Marca da reserva | Na aula 9, uma liberação atrasada da primeira reserva de A conseguiu remover a terceira. A nova aquisição usa outra marca. Exigimos retorno zero para a mensagem antiga e preservação da nova reserva. Voltar à marca antiga fez o teste falhar. |
| Pressão nas conexões | Na aula 14, segurei a trava 19 com uma conexão e confirmei cinco escritores na fila em `pg_locks`. Com seis vagas, abrir outra conexão para a última leitura esgotou o grupo. A nova implementação usa `LerDiario` na própria conexão da transação. O teste terminou no corte 3 e os cinco lançamentos levaram o próximo corte a 8. A conexão de inspeção é exclusiva de uma prova sem fila. |

A aula 8 já recusava reescrever a mesma versão. Conservei essa prova. O manual distingue os dois reconstrutores e os seus rascunhos. Cada instalação ganha um nome para separar os dados de estudo. Ao retirar a aula 15 de uma cópia, `validar` e `montar` apontaram o arquivo ausente. A tentativa de montar 16 também parou antes da compilação.

A segunda fase técnica reuniu outros três revisores. A aula 12 passou a exigir 503 na indisponibilidade intencional do painel. O revisor conferiu novamente essa condição.

No ensaio com o cliente HTTP, troquei a resposta da indisponibilidade por uma exceção que produziu 500. O verificador anterior aceitou a aula. O novo interrompeu a execução, indicando a diferença entre 503 e 500.

## Montagem e primeira leitura

Entreguei aos leitores apenas as 17 páginas, começando pelo Sumário e pela Montagem A. Cada um transcreveu os 27 arquivos e executou em Docker a regra da aula 1, em um projeto mínimo sem dependências externas. Os três obtiveram sucesso, a recusa prevista e recuperação. Depois de congelar as cópias, comparei conteúdo e permissões com o pacote e a referência. Rodei na bancada os casos 5, 14 e 15, um por cópia. Os três terminaram com os resultados esperados também por consulta direta ao PostgreSQL.

- A1 perguntou em que momento abrir a primeira aula. Esclareci a sequência até “A primeira prova” e a retomada dos serviços depois de `down`. O terminal agora mostra os dois prazos absolutos, o cabeçalho das consultas e a fonte durante a pausa da final. Indiquei onde acompanhar as recusas já preparadas na aula 5 e a versão repetida na aula 8.
- A2 e A3 partiram da dúvida sobre a ordem de inscrição. A entrada agora recebe Duna, Lago e Caju separadamente da referência. Tirar o segundo critério fez a prova falhar. Os três leitores pediram as alterações exatas para a variação da aula 4. Segui as três substituições descritas e obtive um registro na posição 1.
- A2 mostrou uma janela entre a última leitura e o bloqueio. Inverter a ordem das operações ainda passava na prova inicial. A nova inspeção antes da leitura, além da já existente antes da troca, recusou essa inversão. Distingui a pausa da reconstrução da ordem de atendimento dos recibos. Duas tarefas iniciadas juntas não demonstram por si mesmas uma espera na trava.
- A3 observou a diferença entre devolver o corte e registrá-lo junto com a lista. O texto explica o que um cliente consegue conferir depois de uma interrupção. Também separei a disputa de dois reconstrutores da reconstrução única na final.
- Também testei duas implementações sugeridas por A3. Tratar zero como falta e retirar `PX` das reservas passavam. Na aula 6, após zerar Lago, duas consultas juntas precisam de uma única ida ao banco. Na aula 9 cada reserva aceita precisa de `PTTL` positivo até 30.000 milissegundos. As duas alterações indevidas foram recusadas.

## Segunda leitura

B1, B2 e B3 partiram de novas pastas com as páginas `aca4e471036d`. Repetiram a montagem sem o pacote e a prova isolada da aula 1. Cada tentativa correspondeu aos 27 arquivos da sua edição. As três provas de integração com consulta independente ao diário passaram.

- B1 separou a montagem do ensaio reduzido, que dispensa Npgsql. Seguindo a experiência da aula 8, troquei `>=` por `>`. A mensagem foi `reescreveu a mesma versão`. Restaurei a comparação e a aula passou. O texto distingue essa exceção do código 42, identifica a verificação interna de prazo e adia o encerramento da bancada até confirmar o sucesso.
- B2 questionou o isolamento da compilação com `DESTINO` explícito. Depois de compilar a aula 2 e retornar à 1, o verificador anterior ainda incluía `02.cs`. A nova versão recusou o diretório ocupado, preservou o arquivo e aceitou um diretório novo. Delimitei o que a leitura de dois valores após um script demonstra na aula 11 e a finalidade das publicações com o mesmo corte na aula 14.
- B3 perguntou o que ocorreria se o resumo vencesse antes da correção. Provoquei o vencimento e obtive `prazo=-1` na versão antiga. Agora `SET` exige a presença da chave com `XX` e mantém o prazo com `KEEPTTL`. O teste detectou a retirada de `XX`. Depois da restauração, o prazo absoluto permaneceu idêntico e a correção posterior ao vencimento manteve a chave ausente.
- Também por indicação de B3, interrompi as tarefas de reconstrução com exceções controladas antes do sinal das aulas 14 e 15. As duas versões anteriores mostraram um esgotamento de tempo. Com `EsperarSinal` e `Task.WhenAny`, os dois casos passaram a apresentar a mensagem original da tarefa.

## Terceira leitura e confirmação

As alterações de programa motivaram uma nova confirmação independente. C1, C2 e C3 receberam as páginas `0985f91ab065`, montaram as aulas em ordem, testaram a primeira em um projeto temporário e preservaram os arquivos. Depois repetiram a leitura das páginas 1, 4, 5, 8, 13, 14 e 15, aplicando os exemplos em outra cópia.

- C1 precisou voltar ao bloco completo para chamar a validação da aula 4. Agora o exercício inclui o comando completo. O texto aponta quais aulas reiniciam o diário e como recuperar a final antes de consultar o Redis. Encerrar os atalhos no modo de erro ainda deixa Lago com −12 nessa cópia.
- C2 encontrou na aula 5 a explicação da diferença entre repetir e demonstrar sobreposição. Na aula 13 distingui a conferência posterior da verificação de tamanho antes da troca na aula 14. Também conferi a trava depois da troca e os dois retornos do mesmo recibo na final.
- C3 encontrou na aula 6 a resposta para a dúvida da aula 2 sobre ausência e zero. Na aula 8 incluí a verificação de prazo do perfil, a preservação do instante nas recusas e a repetição de uma gravação antiga depois da perda da chave. Na aula 14 a montagem agora prepara o conjunto de equipes antes de adquirir a trava e incorpora somente os nomes dos lançamentos adicionais dentro dela.
- Os três verificaram a contagem da aula 8 mais uma vez. A edição distingue as quatro tentativas iniciais das duas posteriores e identifica a comparação interna do vencimento.

Parti da primeira transcrição da terceira rodada e da versão corrigida. Retirei `EXPIRE` do perfil, antecipei a confirmação da transação para antes da troca e suprimi o segundo envio de `f4` na final, um por vez. As três variações passavam antes. As novas provas recusaram cada uma pelo motivo esperado, respectivamente perfil sem prazo, janela aberta e recibos incorretos.

## Evidências e limites

- A identificação das páginas é o prefixo do SHA-256 dos Markdown concatenados em ordem de nome. A primeira rodada usou `1ed16d8ff1cc`. A confirmação final usou `2ac49f50da7e`. Nos três grupos os alunos transcreveram os exemplos com auxílio de scripts próprios. Os arquivos gerados, o projeto mínimo usado para a primeira regra e as adaptações de teste ficaram fora da entrega.
- A partir do Sumário, as 17 páginas permitem remontar os 27 arquivos do pacote. Conferi caminhos, bytes e permissão de execução. O leitor encontra o programa abreviado em `m`. O pacote foi refeito pela lista de arquivos do projeto. A revisão preserva capa, ilustrações, licença e rotas. Verifiquei 70 referências locais e a sintaxe de 38 blocos de terminal.
- A prova completa executa `bash scripts/validar.sh` com o SDK 10.0.405, Redis e PostgreSQL na bancada Docker. Para cada aula o programa exige a execução correta, a falha prevista com código 42 e o critério daquela aula, e a recuperação. No diário das montagens independentes, conferi por SQL o recibo único e 18 pontos de Lago na aula 5, a quinta súmula com 19 na aula 14 e cinco recibos distintos e três totais de 18 na aula 15.
- As provas de reserva e expiração usam o relógio do Redis e remoção controlada. As provas de ordem escolhem momentos de pausa. Não medem disponibilidade ou rendimento em produção. Não há cluster, perda do banco ou teste humano nesta rodada. A integração foi conduzida pela coordenação e os estudantes fizeram a transcrição e o ensaio isolado.

As quatro passagens integrais deram, cada uma, 30 sucessos, 15 falhas previstas e 15 recuperações. Na final, Lago apresentou 18, 12 e 18 pontos no painel. Os três leitores da última rodada confirmaram as correções, inclusive a contagem de escritas. Concluí a etapa C sem pendência relevante identificada no escopo do livro. Sem envio ao GitHub ou à Railway.
