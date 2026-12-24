# (16/34) Avisos · Integrações, filas e processamento assíncrono

Revisão em português da base local `831cf8c`, com agentes independentes. O primeiro ciclo tratou do [projeto de referência](../../books/csharp/avisos/project/README.md) e o segundo, dos [13 capítulos](../../books/csharp/avisos/pt-br/Sumário.md). Os ensaios usaram dados sintéticos, um provedor fictício e instâncias reais de SQLite e RabbitMQ em laboratórios descartáveis.

## Projeto de referência

A primeira revisão de negócio mostrou que, sem chave, duas tentativas aceitas e um só efeito contradizem o provedor desta bancada. As duas outras revisões, de execução e de isolamento, localizaram um efeito inesperado em `volatil estranho`. O teste voltava com o código 2 correto, mas já tinha aberto o banco. Um banco previamente inicializado podia esconder esse acesso. Também verifiquei o que acontecia com dois textos diferentes no mesmo pedido e com uma aceitação HTTP ainda sem confirmação final.

1. Rodei `dotnet build tests/Checks -warnaserror` e `dotnet test --project tests/Checks --no-build --output Detailed` com os novos testes sobre o código anterior. Falharam cinco de 66 casos. O histórico contraditório produziu uma conclusão, o texto repetido recebeu 200, o processo filho criou o banco e os dois clientes aceitaram 202.
2. Cada filho passou a receber um caminho novo. A central recusa a variante volátil desconhecida antes de criar tabelas. O provedor rejeita o campo de texto duplicado e não cria histórico. A confirmação do envio exige 200, e a conciliação sem chave exige uma única tentativa e um efeito. Os 66 casos passaram e o arquivo reservado ao estudante continuou ausente.
3. Na segunda fase, duas leituras localizaram a mesma ambiguidade na consulta ao histórico. O novo caso usa um corpo completo com 202 em vez de 200 e confere o estado por outra abertura do SQLite. O terceiro revisor mostrou que consultar o canal que acabou de receber uma mensagem podia esconder a falta de ACK. A prova agora reabre a conexão e examina ambas as filas.
4. Recolocar o aceite de uma resposta provisória fez a prova de conciliação falhar. Em cópias independentes, retirei a confirmação na separação e depois na reposição. Em ambas as experiências `ReporSoQuandoSeguro` falhou como esperado. Depois de restaurar o código, os 67 casos passaram e os três revisores técnicos encerraram sem nova pendência relevante.

Atualizei o manual e o atalho de rede para identificar cada bancada temporária sem reutilizar volumes de outro ensaio. Na imagem Release, a execução de `compose.rede.yaml` confirmou cinco quedas, seis históricos e a saída normal do cliente, também após a correção da consulta.

## Montagem inicial pelo sumário

A primeira turma recebeu somente as páginas em português da versão `baaf9ebcbcf2`. A transcrição assistida por scripts partiu de pastas vazias. As três tentativas, preservadas antes da comparação, chegaram aos mesmos 43 arquivos de referência, com 34 substituições. Os 13 estados passaram na validação integrada com o broker. Houve 18 defeitos deliberados identificados pelos testes nas cópias.

- A1 observou B substituir A com `DropOldest` e a recuperação com `Wait`. Faltava distinguir um banco sem pedidos de um volume novo, além de reiniciar serviços depois de `down` na aula 12.
- A2 confirmou que só o retorno de uma escrita não prova a preservação do item anterior. O leitor de eventos recusa a repetição de `ComChave`, mas ignora a repetição de campos que não conhece. O contador de entregas também precisava ser observado junto com as atividades, durante o ciclo sem trabalho.
- A3 provocou a troca de 409 por 200 e restaurou a recusa. Detectou dois efeitos no mesmo ID ao enviar duas vezes um cabeçalho de chave vazio. A falta de um histórico detalhado em caso de erro no ensaio da rede dificultava o diagnóstico.

## Retorno ao projeto

O novo ciclo conferiu o registro original depois de uma troca de texto recusada e o único aviso que deve restar na caixa. Em cópias, substituir o texto mesmo respondendo 409 e retirar o primeiro item mesmo recusando o segundo acionaram as duas provas. Revertidas as alterações, os cinco testes do provedor e os quatro da caixa passaram. O teste do turno acompanha o incremento efetivo junto das duas atividades. A variação que contou o ciclo vazio foi detectada. No ensaio da rede, a conferência passou a mostrar os números recebidos, incluindo os dois lados da comparação quando há divergência.

O provedor agora reserva o modo sem chave para o pedido sem esse cabeçalho. Uma chave recebida precisa ter um só valor, igual ao identificador. A primeira prova em memória ainda obteve 200 com o valor vazio. Passei esse teste a `UseKestrel(0)`, com porta escolhida no próprio contêiner. Pelo caminho HTTP o provedor recusou a chave vazia e a divergente com 400 e o histórico ficou ausente. Ao recolocar a aceitação do valor vazio, `RecusaChaveDiferente` falhou. Restaurada a regra, os 67 testes passaram. O ensaio de rede voltou a conferir os seis históricos, incluindo duas tentativas com um efeito e duas com dois efeitos.

Os três revisores técnicos conferiram as mudanças e o teste com Kestrel recebeu uma última leitura de contrato. Sem nova pendência relevante. Um ensaio precisou de outra bancada depois que o Docker perdeu uma camada da imagem temporária. A repetição foi concluída sem interferir nos volumes de estudo.

## Segunda leitura

O texto passou a distinguir resposta 503 de espera sem resposta, excesso de capacidade de fechamento e campo reconhecido de extensão ignorada. Esclareci o início com banco sem pedidos, o reaproveitamento dos volumes, a retomada depois de `down`, o histórico pendente e a prova do ciclo vazio. A segunda extração (`ab8393fdbfba`) reproduziu os 43 arquivos. Conferi os 27 destinos de links internos e a sintaxe dos 33 blocos de terminal do guia e dos capítulos, separando instruções de trechos parciais de arquivos.

Cada uma das três novas tentativas independentes reproduziu os mesmos 43 arquivos, incluindo as permissões de execução. B1 enviou o mesmo ID primeiro sem e depois com chave, em Kestrel. O segundo código passou de 409 a 200 ao retirar a proteção. Um teste que só examinasse um efeito deixaria escapar a segunda tentativa. B2 observou que, ao relaxar a regra de leitura, dois valores opostos de `ComChave` deixavam valer o último, em qualquer ordem. Recuperada a regra, a extensão `Cor` continuou tolerada e o campo contraditório voltou a ser recusado. B3 confirmou a perda do aviso original ao descartar o primeiro da caixa e a necessidade de testar a chave repetida em um mesmo POST. A execução das 13 etapas passou e os testes acusaram os 18 defeitos provocados.

## Fechamento do exercício de identidade

Ampliei dois testes do primeiro capítulo. O pedido com duas cópias do ID no cabeçalho deve receber 400 sem gerar registro. Uma terceira chamada que muda unicamente o modo de envio deve receber 409. O registro permanece idêntico ao anterior. Tirei temporariamente a comparação de modo no provedor e os dois casos de `ContaTentativasEEfeitos` falharam. Restabelecida a proteção, os 67 testes passaram.

Três revisores técnicos conferiram o contrato, o cabeçalho e o isolamento dessa prova. Os três estudantes da segunda fase reaplicaram a aula a partir de suas próprias montagens, preservadas antes da releitura. Só `tests/Checks/ProvedorTests.cs` mudou nas montagens. Cada uma reproduziu os 43 arquivos da última extração (`08af2fb29b55`). As três leituras confirmaram as previsões das duas direções, sem nova lacuna relevante.

Em Docker com RabbitMQ, compilei cópias das seis entregas originais e das três releituras com avisos tratados como erros. Cada uma passou nos 67 casos sem criar o arquivo do banco reservado ao estudante. A receita de validação do acervo aplicada à edição final reproduziu as 13 etapas na ordem e voltou a detectar os 18 defeitos deliberados. A última etapa verificou duas publicações para um envio.

A revisão usou agentes e transcrição assistida. A figura da aula 7 ficou fora das entradas de texto. Conferi o destino local, sem avaliar a imagem com leitores humanos. Os testes cobrem o cenário didático, sem usar um fornecedor externo ou dados reais. Sem publicação ou alteração na Railway.
