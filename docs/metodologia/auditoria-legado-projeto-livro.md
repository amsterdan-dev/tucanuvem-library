# (28/34) Legado · Arquitetura evolutiva e modernização de sistemas legados

Parti de `a70261f` para avaliar o [projeto da lavanderia](../../books/csharp/legado/project/README.md). Só depois da rodada técnica atualizei a [edição](../../books/csharp/legado/pt-br/Sumário.md). A entrega da peça 42 precisava sobreviver à troca de leitor, ao recuo e à mudança do gravador.

## Primeiro ciclo do projeto

Três revisores leram o software sem acesso ao livro. O primeiro não encontrou defeito relevante. Reproduzi os dois problemas apontados pelos colegas com PostgreSQL 18.7, .NET SDK 10.0.405 e Kestrel em bancada local.

- A aula 14 aceitava que o turno repetisse o mesmo selo após a inversão, perdendo até o espaço de `[P ]`. Depois da baixa, a repetição de E também passava. A comparação de valores não reconhecia a intenção de escrever. Um gatilho em `UPDATE OF selo` agora recusa ambas com `55000`. A escrita pelo novo campo continua funcionando. A contração remove o bloqueio e sua função.
- Na aula 16, tirei o filtro de pares da candidata. A consulta da ficha 43 respondeu SIM e o plantão terminou com sucesso. O alerta de bastidores incluía as duas peças entregues em qualquer caso. A prova agora exige as respostas de 42 e 43 por HTTP antes de recuar. A mesma alteração foi detectada.

Também troquei 200 por 202 com o mesmo corpo na aula 02, simulei uma falha no controle da comparação na 10 e troquei um dos dois 204 indevidos por 500 na 12. Antes, essas mudanças passavam pela prova normal ou pela falha combinada. Cada uma interrompeu a nova prova com diagnóstico próprio. Revisei os controles das demais falhas, a sequência de aulas, o destino de montagem vazio e a separação das bancadas concorrentes.

## Segunda fase do projeto

Três novos revisores avaliaram o resultado. Repeti os cenários em cópias descartáveis até que os três concluíssem a releitura sem pendências relevantes.

| Alteração deliberada | Evidência |
| --- | --- |
| Ler só o estado novo ao conferir a entrega da 43 | A prova anterior passava. A nova exige a recusa `23514` antes do preenchimento e o selo E intacto |
| Remover o limite de duas linhas | As três conversões ainda ocorriam. A aula 08 agora exige duas na primeira chamada e uma no restante, antes de liberar a 41 |
| Omitir o selo original na correção da 44 | Mesmo nula, a coluna pode esconder uma mudança para X. A aula 09 exige preservar essa nova dúvida e depois a confirmação da peça pronta |
| Traduzir lavagem como P na inversão | A inclusão da 48 agora revela a violação de `corresponde`. A prova confere L na 48 e P na 46 antes do aborto provocado pela 47 |
| Autorizar a 99 ausente em vez de negar a retirada no erro da 04 | A prova aceitava a divergência errada. Aulas 03 e 04 agora exigem a única ficha, o código e o corpo previstos |
| Omitir as duas validações históricas | A recusa do selo X continuava passando. A consulta a `pg_constraint` detectou a pendência nas fichas antigas |

## Reconstrução independente

Na primeira rodada entreguei apenas as 18 páginas em Markdown, identificadas por `505198bdb10d`. Três agentes montaram o projeto na ordem do Sumário e exercitaram a tradução da aula 05 sem rede. Em seguida congelei as tentativas para comparar os 28 arquivos de cada uma com a referência e o pacote. A coordenação executou os testes integrados.

- A1 encontrou duas indicações de quando rodar a primeira prova. A montagem agora remete à validação do capítulo. Na aula 02 separei a escolha de comandos da hora de consultar o banco. Na 14 explicitei por que uma segunda conexão não veria as inclusões ainda sem confirmação.
- A2 e A3 perguntaram por que só P mencionava preenchimento. A tabela da 05 explicita agora as três letras. Com espaços em L e E conferi a tradução e a recusa de reabrir a ficha entregue. A prova na cópia pediu o E com o espaço original preservado.
- Todos anteciparam que retirar o filtro da baixa na 14 interromperia a prova antes da disputa na 45. Confirmei a parada na 42. Ao imprimir a segunda baixa em outra cópia, observei 204. O exercício agora pede identificar essa peça e restaurar a condição antes da disputa.
- A2 e A3 observaram que o cuidado com novos gravadores começa já na inversão. Expliquei que a guarda pelo selo termina ali e que outro programa com escrita arbitrária no estado poderia reabrir uma entrega. A3 também lembrou que a correção da 44 testa os valores atuais. Registrei o limite quando a etiqueta muda e volta ao valor inicial.
- A3 identificou que as leituras finais da 16 precediam as últimas repetições. A2 notou duas mensagens idênticas. Voltei ao software e introduzi em cópia uma mudança indevida para `pronta` acompanhada de 409 na repetição da 41. A versão anterior concluiu com sucesso. Depois de passar as duas tentativas para antes das leituras HTTP e SQL, a prova mostrou a 41 alterada e parou com mensagem própria. Os três revisores técnicos voltaram à mudança e concluíram sem outros achados relevantes.

## Segunda leitura e volta ao projeto

A segunda turma recebeu `ec6edd1bb2e9`. As três montagens coincidiram novamente com os 28 arquivos. B1 conferiu quando salvar a primeira aula. B2 distinguiu a observação manual da 99 do teste automático na 03. B3 notou que o atalho SQL já estava montado. Indiquei como usá-lo na 02 e coloquei a investigação antes de recriar as fichas. Também separei a coleta de evidências da resposta da 03. Com uma compilação da 01 consultei os seis números. Obtive NAO, SIM, NAO, NAO e SIM com 200 e corpo vazio com 404 na 99.

B1 e B3 mostraram que o par de comandos manuais da 16 termina no erro. Consultei a tabela nesse ponto. A 41 estava na lavagem e ainda havia a coluna `selo`. Depois do comando completo equivalente a `./m aula 16`, a 41 estava entregue e restavam duas colunas sem gatilhos. Expliquei quando executar a recuperação e quando o validador já a executou.

B2 e B3 chamaram atenção para o alcance das conferências manuais e automáticas. Voltei à referência para testar três alterações que a segunda edição ainda aceitava. Cada alteração foi recusada pela prova correspondente na edição seguinte.

- Na 05 deixei de traduzir `[L ]`. A prova agora cobre o preenchimento das três letras e a diferença entre espaço inicial e final.
- Na 07 fiz a função SQL deixar de reconhecer `[E ]`. A conferência de cinco etiquetas pela mesma conexão agora compara o resultado com a função C#.
- Na 16 retirei a chamada que elimina a coluna antiga. Mesmo com as cinco fichas corretas, a nova verificação das colunas e dos gatilhos acusou a ausência do corte. A falha intencional passou a nomear o recuo da 42. Registrei ainda que as chamadas iniciadas em conjunto na 15 não asseguram a mesma sobreposição das barreiras em 12 e 14.

O trio técnico voltou às alterações e encerrou a revisão sem pendências relevantes. Nos exercícios adicionais conferi a falta do cabeçalho na resposta 404, a omissão das validações históricas e a retirada da guarda do turno. Na última experiência o primeiro par ainda recebeu 204 e 409, mas uma terceira retirada passou a receber 204. Restaurei os controles nas cópias e repeti as aulas envolvidas.

## Terceira turma e confirmação

Entreguei `34aa57725c94` a mais três agentes. C1 conferiu que era possível construir a imagem antes de escrever a primeira aula. A ordem de criação ficou clara na volta ao capítulo. C2 distinguiu as duas grafias de comando da 03 das duas respostas de cada chamada. C3 pediu a distinção entre a partida após o corte, na 15, e a troca com o servidor funcionando, na 16.

C1 e C2 observaram que na 14 o código é um número devolvido por chamada direta. A demonstração por HTTP desse gravador vem na 15. C3 distinguiu o fim do botão do fim da compatibilidade do banco. O painel termina junto com o primeiro servidor. Mais tarde a consulta antiga ainda funciona até o corte, mas voltar a usá-la exigiria instalar uma rota compatível com a nova escrita.

C2 também encontrou duas lacunas de prova. Conferi ambas em cópias. Troquei o destino das duas últimas consultas à 42. A fila continuava em `42,44,42` e a versão anterior aprovava. A nova guarda a fila antes do desligamento e exige que permaneça igual. Também fiz a retirada da 99 devolver 404 em vez de 409, primeiro na 12 e depois na 15. A resposta 404 é correta para a consulta da ficha ausente. As duas operações de baixa agora recusam essa divergência. Os revisores técnicos voltaram às alterações e não identificaram outra pendência substantiva.

Os três estudantes da turma C voltaram às seis aulas afetadas. Preservaram as tentativas originais, refizeram as cópias e concluíram sem novas pendências relevantes. Dos 28 arquivos, só mudaram os blocos C# das aulas 11, 12 e 15. A edição resultante é `8ad900a6b230`. Os identificadores de texto são os 12 primeiros dígitos hexadecimais do SHA-256 dos arquivos Markdown concatenados por nome.

## Evidência e limites

Nas três turmas, os nove agentes trabalharam sem pacote e sem acesso ao projeto de referência. Usaram transcrição dos blocos e um ensaio isolado da regra da aula 05 em Docker. As nove provas passaram pelo acerto, pelo erro com código 42 e pela recuperação. A coordenação comparou as entregas e executou os ensaios integrados. Em cada trio, uma cópia executou a disputa da 12, outra a inversão da 14 e a terceira o plantão da 16. Usei bancos separados e conferi por SQL as cinco fichas, o selo antes da remoção e sua ausência depois do corte. O plantão terminou com 41, 42 e 43 entregues, 44 em lavagem e 45 pronta.

A validação integral do pacote percorre as 16 aulas com 32 execuções corretas, 16 falhas intencionais com critério e código exatos e uma contraprova do cabeçalho na 04. Conferi ainda os 42 blocos de terminal, 74 destinos locais, o pacote reproduzido a partir dos exemplos e o inventário de seis recursos.

A avaliação usou dados fictícios, servidores locais e conexões separadas. Não mede duração de migração em escala ou coordenação entre réplicas. Os agentes receberam as páginas sem imagens binárias. Não houve piloto com leitores humanos, envio ao GitHub ou publicação na Railway.
