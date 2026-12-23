# (4/34) Almoxarifado · projeto e montagem independente

Revisão de *EF Core e PostgreSQL*, em português, a partir de `93f7399`. A [referência](../../books/csharp/almoxarifado/project/README.md) acompanha os [16 capítulos](../../books/csharp/almoxarifado/pt-br/Sumário.md). Os agentes técnicos leram o projeto em duas fases de três. A segunda equipe retomou os pontos alterados depois das correções. A coordenação executou as provas em cópias e bancos descartáveis.

## O que precisava de uma prova melhor

- **Relatório.** Antes da primeira retirada, o cliente agora exige que a peça apareça com saldo 3 e zero unidades entregues. A partir da introdução do histórico, ele guarda os dois UUIDs aceitos entre os pedidos de 2, 2 e 1 unidade. A operação recusada fica fora do extrato.
- **Plano da consulta.** Antes, todas as peças tinham 20 unidades retiradas. Agora esperamos 30 nas ímpares e 10 nas pares. Fixar a subconsulta na peça 5001 interrompeu a prova. Restaurar a correlação devolveu 100 linhas e 2 mil unidades.
- **Relações.** Usar o filtro abaixo de 4 no lugar de acima de 2 preservou as contagens 3 e 2 e passou na prova anterior. A comparação das quantidades detectou a troca. Após restaurar o predicado, as saídas filtradas voltaram a ser 3 e 4.
- **Pedidos.** A prova original aceitou uma cópia que devolvia sucesso para uma chave inédita sem saldo. O cliente agora exige 409 e extrato inalterado. Dois clientes iniciados juntos também podem ser atendidos em sequência. Por isso, a bancada editorial mantém a linha da peça bloqueada até observar os dois débitos em espera no PostgreSQL. Com a segunda busca do recibo retirada em uma cópia, um dos clientes recebeu 409 indevidamente.
- **Prateleiras.** Com uma comparação SQL incorreta, a rotina informou zero alterações e zero pendências mesmo com um nulo. A conferência independente no banco detectou a falha. Restaurada a seleção, a peça antiga ganhou PENDENTE e a etiqueta C-14 permaneceu intacta. A verificação foi estendida até a migration obrigatória.
- **Bancada.** A recuperação de uma etapa no README agora isola o nome do projeto, a pasta e a porta num subshell. Assim o último comando volta a atuar no projeto de origem mesmo que as variáveis já estivessem exportadas.
## Controle e recuperação

Em cópias, a bancada detectou um comprovante devolvido para uma intenção concorrente de outra quantidade e uma transação que perdeu a chave original. Ao restaurar o código, as duas tentativas idênticas geraram duas confirmações e uma saída. Na disputa entre pedidos de uma e duas unidades com a mesma chave e saldo três houve uma confirmação, uma recusa e uma saída da quantidade aceita. A consulta direta confirmou o saldo. Ocultar peças sem retiradas e gravar outro UUID no débito de duas unidades também fizeram o cliente falhar. A referência passou novamente.

A primeira execução do roteiro auxiliar de conferência não tinha semeado ANEL-42. Repetimos a prova com esse registro na tabela ainda sem a restrição. Em outra bancada vazia, criamos o cadastro pelo cliente da etapa 02, observamos 201 e reiniciamos o PostgreSQL. O ID consultado pelo SQL continuou sendo 1. O GET pelo ID respondeu 200 e o cadastro repetido, 409, sem alteração da linha.

## Leitura a partir das páginas

Cada agente recebeu apenas o sumário e os capítulos, em pasta própria. As impressões abaixo são os primeiros 12 dígitos do SHA-256 da concatenação dos Markdown por nome. Os agentes montaram o material em ordem. A coordenação ficou com o banco, a geração das migrations, a integração e as comparações.

### Diagnóstico · `d024ca80b137`

- `almox_a1` registrou a ambiguidade do cadastro na retomada. Ao quebrar e restaurar a validação da etiqueta reservada, observou 400, 500 e 400.
- `almox_a2` questionou a identificação de dois bancos pelo nome e a visibilidade de uma transação em outra conexão. Testou o mapeamento de versão, retirou a proteção e recuperou o resultado após restaurá-la.
- `almox_a3` apontou a perda da configuração e o risco de diagnosticar a API só pelo cliente SQL. Observou a falha ao iniciar sem configuração e a recusa 400 da etiqueta reservada depois da recuperação.

As três entregas congeladas coincidiram com os 30 arquivos da etapa 16 dessa edição. Ajustamos a retomada nos dois primeiros capítulos e distinguimos a previsão para duas unidades da disputa com uma unidade na aula 5. A prova descartável recebeu um identificador independente da senha e do PID. Em caso de falha do cliente HTTP, o roteiro consulta o log da API antes da limpeza. Com um substituto do comando Docker nas etapas 07 a 16, verificamos o código zero no sucesso e o código original 28 se o cliente falhar, mesmo com erro 17 ao consultar o log. Em cada execução a limpeza usou o nome do mesmo projeto.

A aula 8 passou a consultar a tabela temporária na própria sessão. Na aula 9, a troca do operador do cursor acontece só depois que o cliente está pronto e há uma mensagem para a verificação exata de duas linhas. A aula 10 mantém os dados não confirmados na mesma transação. A aula 13 relê a etiqueta após a última escrita e imprime o ID da peça para conferência no SQL.

### Segunda turma · `b307ba9f1d77`

- `almox_b1` detectou o saldo 2 em vez de 1 em uma cópia com a fórmula alterada e restaurou o débito. Apontou que as janelas A e B já estavam ocupadas na hora de consultar o SQL.
- `almox_b2` compilou a versão 12 e a final. O ensaio de `IsRowVersion` devolveu 0, 7 e 0. Observou que reenviar uma intenção pode produzir o primeiro comprovante.
- `almox_b3` confrontou uma chave com outra peça e recuperou a resposta 409 depois de uma alteração que respondia 200. Levantou a necessidade de distinguir a queda do processo da espera pela porta.

Os 30 conteúdos coincidiram nas três montagens. B1 permitiu a execução direta de quatro roteiros chamados explicitamente pelo interpretador, sem mudar o comportamento. Mantivemos a sessão B com as variáveis, indicamos a troca temporária em uma única pasta e deslocamos o exercício de saldo para depois da primeira prova. Os conflitos da etapa 12 agora têm estoque suficiente tanto para a outra quantidade quanto para o outro cadastro. A convivência passa a identificar uma API que terminou prematuramente sem imprimir o conteúdo da exceção. Na etapa 16, encadeamos os comandos com `&&` para que um sucesso posterior não esconda uma falha. A resposta do exercício final separa a consulta do comprovante já registrado da tentativa de concluir a operação.

No ensaio editorial, houve 74 conversões de registros antigos na etapa 14, seguidas de zero. A prova conferiu a etiqueta C-14 antes e depois da migration seguinte. No banco criado diretamente com o esquema final esse cenário é impossível. Explicamos a diferença no capítulo. A inversão do cursor para `>=` provocou a mensagem sobre a página de duas linhas. A restauração de `>` recuperou a leitura. O plano SQL registrou presença e ausência da tabela temporária no mesmo PID. As etiquetas conferidas no HTTP para as peças 118 e 126 corresponderam a A-07 nas duas linhas consultadas pelo SQL. A imagem Release passou pelo cliente e a restauração do banco conferiu dados, migrations e escrita na cópia.

### Repetição dos exercícios

Em uma bancada descartável recriamos o modelo nas etapas selecionadas e conservamos a base entre as verificações. As migrations dessa prova foram auxiliares. A comparação dos seis arquivos de migration com seus pares de metadados e do snapshot é feita pela reconstrução completa, sem depender desses atalhos. A ausência do mapeamento de versão na etapa 04 levou à exceção esperada por dupla retirada. Restaurada a linha, só um balcão venceu. Na etapa 05, mantivemos a chave e o ID enquanto a API era reiniciada. Na etapa 12, o cliente revisado passou nas duas colisões com saldo suficiente e na repetição com saldo zero.

A conferência SQL da etapa 05 retornou saldo 0, dois comprovantes e três unidades. Ao iniciar a versão anterior sem configuração, o roteiro da convivência detectou o encerramento e indicou `System.InvalidOperationException`. Com a configuração restaurada, a peça 20 ficou com saldo 1 e etiqueta B-09. Na cópia que subtraía 1 independentemente do pedido, vimos “Esperava saldo 1, recebi 2”. Restauramos a fórmula, recompilamos e repetimos o cliente com sucesso.

### Terceira turma · `4c72a98887ba`

As três reconstruções coincidiram com os 30 arquivos, inclusive a permissão do atalho. `almox_c1` publicou a versão 12 no laboratório, compilou a final e comprovou a sensibilidade do mapeamento a `xmin`. `almox_c2` verificou a projeção SQL com a coluna, sem ela e de volta à leitura original. A dúvida comum sobre o terminal B levou a indicar a volta ao shell no capítulo 6. Também distinguimos o instante de leitura pelo EF dentro do POST do momento em que o operador viu uma tela. `almox_c3` fez a API falhar sem configuração e recuperou a partida. Percebeu que comparar dois corpos vazios permitiria aprovar a convivência sem provar que houve recibo.

Agora o teste valida status, número de documentos e conteúdo de cada resposta antes da comparação. A troca acidental da pasta anterior por uma cópia da versão nova também tem diagnóstico. O texto explica como preservar os fontes da etapa 12 e republicar essa versão no laboratório.

No controle com PostgreSQL, duas leituras da peça pela API local mostraram saldo 2 e omitiram a versão. Dois POSTs rastreados sucessivos retornaram 204. O banco terminou com saldo zero e dois movimentos de uma unidade. Ao apontar o processo anterior para um binário atual, o controle registrou 200 onde deveria haver 404. A versão modificada que respondia 200 sem documento foi recusada. Repetimos com a publicação da etapa 12 e a atual. A peça 3 manteve saldo 1 e etiqueta B-09.

### Quarta turma · `a06580f32be3`

Os três alunos chegaram aos mesmos 30 arquivos, sem diferenças de conteúdo ou permissão. `almox_d1` observou a baixa incorreta e a recuperação e registrou o risco de aceitar a omissão de `next`. `almox_d2` demonstrou que comparar só o UUID não distingue uma peça diferente. Identificou também uma lacuna entre o envio antigo e a segunda via. `almox_d3` recuperou a publicação do capítulo 12 a partir dos fontes e apontou a saída antecipada na espera pelos envios concorrentes.

O cliente agora espera pelos dois processos e identifica o envio que recebeu um status inesperado. Exige o campo de continuação também no histórico vazio e repete a etiqueta em branco depois de haver uma localização real. A prova de convivência consulta o saldo e o histórico das duas APIs antes e depois da segunda via. Substituímos a retirada da versão 12 por uma confirmação sem escrita. O saldo incorreto foi detectado antes do envio à versão nova. Ao restaurar a escrita, a peça 4 conservou saldo um e prateleira B-09. Na regressão que impedia a segunda confirmação, o cliente identificou o envio que recebeu 409. A implementação restaurada passou novamente.

### Quinta turma · `9a7bc94d4a95`

`almox_e1` e `almox_e2` compilaram as 13 etapas com mudanças em C#. O primeiro verificou a perda e a recuperação do mapeamento da versão. O segundo testou a troca de peça e de quantidade mantendo o UUID. `almox_e3` compilou as versões 12 e final, observou a falha sem configuração e recuperou a partida e as seis respostas HTTP que testou. Os 30 arquivos coincidiram com a edição recebida. E1 deixou executáveis os quatro auxiliares que o texto chama por interpretador.

A revisão técnica da espera pelos processos apontou que um erro de transporte podia virar um 1 genérico. Preservamos o código do primeiro envio em caso de duas falhas e o do segundo quando só ele falha. Testamos a espera com pares controlados de saídas 0/0, 28/0, 0/22 e 28/22 nos capítulos 12 a 16. Os códigos finais foram 0, 28, 22 e 28. A mensagem do capítulo 16 distingue o 404 esperado na versão antiga de uma falha de localização na nova.

## Decisão

Após congelar as entregas, os três últimos agentes remontaram o conjunto com as páginas 12 e 16 atualizadas. Na edição `c0869dfd1bd6`, todos reproduziram os 30 arquivos byte a byte, com o atalho executável. A diferença inócua de permissões nos quatro auxiliares de E1 permaneceu. Os três verificaram a sintaxe e compreenderam a espera e a distinção entre versões. Não ficou questão relevante em aberto no percurso examinado.

Duas reconstruções completas passaram pelas 16 etapas com PostgreSQL, pelas seis migrations e pelo snapshot. Repetimos os ensaios afetados pelas mudanças posteriores nos scripts e conferimos novamente as 16 extrações, a sintaxe e a ajuda. A geração completa do esquema e a compilação da aplicação não foram repetidas por uma mudança restrita aos códigos de saída do shell e à redação da tabela. A conferência é local, com agentes e dados fictícios. Não mede aprendizagem humana nem operação em produção. Sem envio ao GitHub ou à Railway.
