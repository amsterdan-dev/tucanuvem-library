# (10/34) Escala · Transações, ACID e concorrência com PostgreSQL e C#

Duas fases técnicas de três agentes examinaram o [projeto](../../books/csharp/escala/project/README.md), a partir de `61147cf`. Usamos cópias de ensaio e PostgreSQL 18.7 em Docker, sem expor as APIs do exercício. As contraprovas alteram cópias descartáveis.

## Uma inscrição em turno fechado

Na primeira fase, dois revisores propuseram a mesma corrida. A abriu uma transação, criou `novo` fechado sem confirmar e travou a linha de `manha`. B tentou inserir Eva nos dois turnos, nessa ordem, em um único comando. A confirmou a criação. O SQL original retornou sucesso com Eva nos dois turnos, inclusive no fechado. O gatilho deixava passar o primeiro turno ainda invisível. A referência podia existir quando a chave estrangeira fosse conferida.

Agora o gatilho recusa de imediato a falta da linha com `23503` e `turno_ausente`. A chave estrangeira mantém o nome `fk_turno`. O mesmo lote foi recusado sem nenhuma inscrição. No exercício permanente mantemos a transação criadora aberta e desfazemos ambas. Se a primeira linha passar, a segunda esgota a espera. Retirar a guarda produziu `55P03` e código 29. Recolocá-la recuperou a recusa imediata e a saída zero. O fechamento de um turno existente continuou com espera observada e zero ou uma inscrição, conforme a decisão da primeira sessão.

## A mesma pessoa antes e depois do reinício

A contagem restrita a `m1` aprovava um segundo pedido em `memoria`. Em outra cópia inserimos o pedido adicional durante o reenvio. Para isolar esse ramo, deslocamos a marca de início em um segundo apenas no ensaio. Os dois desvios devolveram zero antes e 38 depois da primeira correção.

Na segunda fase técnica substituímos Lia por Bia na presença inativa e no recibo, mantendo o pedido de Lia e Rui ativo. Mesmo com o total de pedidos correto, a verificação intermediária ainda aprovou a troca. O teste final usa uma junção externa por turno e pessoa, confere o único pedido e exige o recibo da titular. Repetimos a troca e obtivemos 38. Após a restauração, a marcação voltou a zero e a tentativa antes do reinício deu 37. O verificador da etapa 14 passou a provocar o pedido excedente e a troca de titular em cópias separadas.

## Bancada

- Apontamos o cliente Docker para um socket inexistente. A inicialização antiga deixava um arquivo vazio que impedia outra tentativa. Agora a chave só é gravada depois que a geração tem sucesso. A falha deixou a pasta sem `.env`. A tentativa válida produziu o modo 600. Outra inicialização não substituiu a chave.
- Na verificação de dois balcões, inverter a condição do ensaio preliminar provocou o novo diagnóstico e o retorno 45. Restauramos a guarda e vimos zero.
- Conferimos a recusa de uma fonte C# adicional em subdiretório e de um SQL adicional em `db`, com a raiz de teste apontada para a cópia. O [guia](../../books/csharp/escala/project/README.md) agora escolhe comandos de recuperação disponíveis em cada etapa e prevê o encerramento mesmo quando o exercício falha.

Os três revisores da segunda fase releram as mudanças e não apontaram outra pendência relevante.

## Retomada em Docker

O exemplo da etapa 02 recriou oito arquivos iguais aos extraídos do texto. Partimos de um banco vazio e observamos três inscrições de manhã e duas à tarde. O ensaio de infraestrutura recuperou os quinze estados e usou a etapa 15 em rede interna. Antes do reinício viu 37. Após reiniciar o PostgreSQL preservando o volume, o início do processo mudou. O reenvio de Lia devolveu a liberação repetida e a cobertura permaneceu em uma presença e um recibo nas duas verificações.

No mesmo laboratório, dois balcões em processos distintos rejeitaram os campos com U+0000. As quatro solicitações de Eva retornaram 404, 404, 200 e 409. O pedido bloqueado recebeu 503. A disputa seguinte mostrou duas esperas, respostas 200 e 409, dois reenvios cruzados e recusa da troca de pessoa com 409. Nessa execução, Rui permaneceu no turno. A especificação não exige que ele seja sempre o último.

## Reconstruções em português

O verificador percorreu os 15 capítulos em Docker e comparou os 28 arquivos da árvore final. A turma de diagnóstico recebeu apenas o Markdown a partir do [sumário](../../books/csharp/escala/pt-br/Sum%C3%A1rio.md), revisão `1034265f6e0b` (prefixo do SHA-256 das páginas em ordem de nome). Substituímos uma tentativa sem entrega por outro agente com a mesma entrada, sem contabilizar a tentativa interrompida.

- `esc_a1` compilou as etapas 1, 2 e 15 e recuperou a falta de SQL depois do erro MSB3030. No primeiro bloco de terminal, uma falha simulada do Docker com saída 125 ficava oculta pelo `export` seguinte. Reproduzimos o zero indevido, adiantamos a exportação e vimos 125 sem arquivo residual.
- `esc_a3` trocou a recusa de campo inválido por 503 e recuperou seis respostas 400. A sugestão de trocar apenas o recibo de Eva por um de Rui revelou uma falsa aprovação no projeto. O teste terminava em zero porque só contava recibos e pessoas ativas antes de limpar o turno. Voltamos ao projeto. A verificação agora cruza o pedido `nova-eva`, a presença inativa e o recibo da pessoa nos dois momentos. A prova da etapa 15 exigiu 45 para a troca e sucesso com o emissor restaurado. Os três revisores técnicos reconferiram a mudança. Esclarecemos também onde termina a prova de Eva e começa a de Lia e Rui.
- `esc_a2b` compilou os quinze estados. Na publicação local, os cinco scripts SQL estavam presentes. Uma cópia respondeu 409 indevidamente em oito casos e recuperou as recusas 400. A leitura identificou o retorno prematuro da aula 4 e a promessa da aula 7. Esclarecemos que o ensaio do capítulo 10 mantém a criação aberta e observa a recusa. A confirmação intermediária foi uma contraprova da coordenação.

As três árvores congeladas coincidiram com os 28 arquivos da primeira edição testada. Em cópias das entregas conferimos a compilação Release, os cinco SQL, a ajuda e o tratamento de ação desconhecida pelo atalho e pela CLI.

## Precedência do diagnóstico

Trocar a confirmação pelo desfazimento em `janelas prever` preservava indevidamente o retorno 16. As duas leituras anteriores eram suficientes para encerrar a prova. Verificamos o par final antes do palpite. Vimos 17 com duas presenças e nenhum recibo. Restaurar a confirmação recuperou 16 com uma presença e um recibo. Os modos `confirmar` e `desfazer` devolveram zero.

A nova leitura técnica identificou mais duas situações semelhantes.

- Em `inscricao repetir`, ignorar a duplicidade com `ON CONFLICT DO NOTHING` preservava 12 sem o erro da chave. Agora exige-se `23505` da chave de `presenca` e a contagem prevista. Tanto ignorar a duplicidade quanto trocar Lia por Ana devolvem 13, com contagens diferentes. O original recuperou 12.
- Um `CHECK (ativa) NOT VALID` adicional em `presenca` falhou no primeiro comando de `saida atomica`. A prova antiga dizia que o motivo do recibo fora rejeitado e devolvia zero. A corrigida distingue tabela e regra. Vimos 15, seguido de zero com a recusa do recibo restaurada. O desvio permanente fica dentro da transação que sofre reversão.

Repetimos também a troca de 409 por 200. Alterar todos os conflitos para sucesso interrompeu o ensaio de Eva com 45. Alterar só `sem-cobertura` produziu 41 na disputa. A recuperação devolveu zero. O guia preserva os resultados históricos e distingue os atuais. A revisão técnica final confirmou as correções.

## Confirmação e nova contraprova

Os três agentes da segunda turma partiram das páginas `4fc84a719275`, em pastas vazias. Compilaram os quinze estados, reproduziram os 28 arquivos e recuperaram a recusa HTTP 400 após alterar o retorno em cópia. `esc_b1` conferiu nove entradas e `esc_b2` cinco, ambos com 409 na falha. `esc_b3` conferiu seis entradas com 422 na falha. A coordenação recompilou as entregas congeladas, conferiu SQL e CLI e executou o roteiro integrado dos quinze capítulos. As novas regressões das etapas 2, 3, 4, 14 e 15 passaram. A prova de rede com a verificação de Eva também passou nos dois processos.

B2 distinguiu o exercício indireto das chaves nos reenvios da conferência dos vínculos por pessoa no final. B3 questionou a causa da falha em `UltimaGravacao`. A tabela de pedidos tem duas restrições `CHECK`. Para testar o diagnóstico da aula 13, preenchemos a chave vazia e induzimos um resultado inválido apenas nessa chamada. O primeiro roteiro auxiliar encerrou antes do desvio. Corrigimos o roteiro e conferimos os retornos explicitamente. A implementação anterior ainda aceitou a falha e saiu com zero. A atual exige `pedido_chave_check` e apontou `pedido_resultado_check` com retorno 36. Restauramos a gravação e confirmamos 34, 35 e 0 nos modos `nova`, `troca` e `mesma`. Os três revisores técnicos confirmaram o ajuste.

Somente `Escala/Retorno.cs` mudou nas montagens das etapas 13 a 15. Os doze estados anteriores permaneceram idênticos.

## O que ficou gravado no fim da disputa

Repetimos a execução das etapas alteradas de 13 a 15 com as novas regressões, seguida da comparação dos 28 arquivos. Os agentes `esc_c1`, `esc_c2` e `esc_c3` reconstruíram os 28 arquivos das páginas `5b6978c314fd`, com 32 substituições exatas. C1 confrontou uma previsão errada de 409 com cinco recusas 400. C2 testou a recuperação das entradas inválidas. C3 retirou e restaurou a recusa do caractere nulo na chave.

Duas sugestões de C2 e C3 levaram a novos ensaios sobre a permanência de uma decisão. Trocamos apenas o resultado gravado para Eva, de inativa para liberada. Separadamente, mudamos a chave do pedido de Lia no caminho que recusa a troca de titular. As duas cópias devolviam zero. Os retornos HTTP continuavam corretos naquela rodada, mas o pedido seguinte poderia obter outra decisão.

Voltamos ao projeto e à prova da aula 15. Agora comparamos trincas de chave, titular e resultado, inclusive depois da tentativa recusada. Confirmamos 45 no primeiro desvio e 44 no segundo. O original restaurado devolveu zero. A consulta manual passou a mostrar também as chaves. Os três revisores técnicos não apontaram nova pendência. A nova transcrição mudou apenas `Escala/Plantao.cs` na etapa 15.

## Conferência da edição

A etapa 15 corrigida detectou as duas decisões inconsistentes e o recibo trocado. Após restaurar o código, confirmamos a versão em processo e a prova de rede com reinício, dois balcões e duas decisões no banco.

Três agentes novos montaram os mesmos 28 arquivos da revisão `a4b069157992`. As 32 substituições foram inequívocas.

- `esc_d1` mostrou que omitir a mudança no arquivo de projeto da aula 7 deixa a compilação passar, mas perde `turnos.sql`. Ao restaurar a mudança, o SQL reapareceu. A publicação local preservou os cinco scripts. Na aula 2 esclarecemos que trocar Lia por Ana é uma alteração no ramo de `inscricao repetir`.
- `esc_d2` conferiu os cinco scripts e a recuperação de sete entradas inválidas, inclusive U+0000. Antes de receber a tarefa, consultou o estado do Git e o índice da arquitetura do leitor. Não consultou a solução nem outra tentativa. A dúvida sobre o isolamento entre projetos é tratada na primeira aula. As figuras estavam fora das entradas dos estudantes. Conferimos os destinos locais na edição.
- `esc_d3` recuperou as oito recusas 400 após forçar 422. A primeira dúvida sobre o código de saída da aula 7 gerou a última correção. Mantivemos os nomes das regras e invertemos os dois SQLSTATE do gatilho. Antes, obtivemos 21 e 22, apesar da troca. Agora o comando também valida o código do servidor e recusa os dois desvios com 23. Restauramos o gatilho e observamos 21, 22 e 0 para os turnos ausente, fechado e aberto. Os três revisores técnicos conferiram o ajuste.

A turma D preservou as primeiras tentativas e refez o percurso em pastas vazias com a aula 7 corrigida. D1 e D3 simularam oito combinações cada. D2 detectou duas classificações indevidas com a guarda antiga e confirmou os dez casos com a nova. Os três conferiram também a frase sobre Ana, que não mudou nenhum arquivo de projeto. Não apontaram outra pendência relevante.

A edição em português `4f00e739a970` tem 31 destinos locais conferidos. Comparamos as três reconstruções finais com a referência, inclusive a permissão do atalho. A coordenação compilou cópias dessas três árvores em Docker, verificou a ajuda, a ação desconhecida e os cinco SQL no resultado. A mudança em `Turnos.cs` afetou as etapas 7 a 15. Repetimos as nove com PostgreSQL, incluindo a recusa do SQLSTATE trocado e a recuperação. Os 28 arquivos finais coincidiram novamente. Os seis estados iniciais permaneceram iguais aos do teste completo anterior.

Esta é uma revisão local com agentes. A coordenação executou os testes com o banco e os serviços em bancada descartável. Não avaliamos estudantes humanos, queda abrupta, perda do volume ou desempenho sob carga. Nenhuma entrega externa foi feita.
