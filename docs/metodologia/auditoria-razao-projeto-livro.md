# (20/34) Razão · Processamento financeiro e consistência de dados

Parti da base local `7150b69`. Conferi o [laboratório de referência](../../books/csharp/razao/project/README.md) em duas fases de três revisores cada. Depois, a reconstrução começou no [sumário em português](../../books/csharp/razao/pt-br/Sumário.md). Usei uma feira fictícia, dados descartáveis, SDK 10.0.405 e PostgreSQL 18.7 na rede interna da bancada.

## Primeira fase técnica

A revisão de regras conferiu conversão, limites, divisão de restos, sinal e natureza das contas. As outras duas revisões apontaram três diferenças observáveis.

1. **Estorno.** A compra recusava a chave vazia. A devolução aceitava essa chave. Na versão anterior, logo depois de pagar 400 pelo bolo, o estorno com uma cadeia vazia devolveu `true` e o saldo subiu para 1.000. Agora a função recusa identificadores em branco antes de abrir a conexão. Conferi o saldo de 600, a ausência de recibos órfãos e a devolução válida seguinte. Retirar apenas a guarda da chave da devolução fez a prova nova parar com o erro 42 esperado.
2. **Conciliação.** Comparei as linhas de diagnóstico na execução normal e na defeituosa. As quatro linhas eram idênticas porque o defeito descartava uma lista já calculada e impressa. Agora, no primeiro caso, o atalho errado compara os totais antes da junção e informa que omitiu a conferência por chave. Na execução correta, as duas vendas trocadas voltam a aparecer. No segundo caso as ausências continuam visíveis nos dois modos. A aula 15 pede sempre a comparação por chave.
3. **Fechamento ausente.** Na cópia antiga, retirei a última aula e substituí a execução individual por um registro dos números selecionados. A seleção acabou em 14 com sucesso. O validador completo agora exige 01 a 15 e confere os arquivos antes da compilação. Na prova com o programa corrigido, a retirada da última aula devolveu 2 e identificou a etapa 15. O manifesto e a conferência editorial também exigem a lista completa.

## Segunda fase técnica

As revisões independentes de estorno, dados e execução confirmaram as correções. Executei as etapas 11, 14 e 15 com sucesso, falha intencional e recuperação. Vi os dois caixas vencerem em execuções distintas. A leitura repetível mostrou 1.000, 1.000 e depois 900. O fechamento separado mostrou 1.000 no caixa, 200 no vale, 800 para a barraca e zero diferenças. Com outra chave depois da resposta perdida, o vale ficou em 100, a barraca em 900 e surgiu uma divergência. A recuperação pela chave original restaurou o resultado correto.

## Primeira leitura independente

Os três agentes receberam apenas as 17 páginas, com resumo SHA-256 iniciado por `a4b5a0d3fcd7`. Começaram do sumário, montaram a infraestrutura da Montagem A e transcreveram as quinze aulas. Congelei os três projetos antes da comparação. Os 27 arquivos de cada um coincidiram com a montagem extraída das páginas e com o pacote dessa rodada.

Cada agente testou as aulas iniciais numa cópia sem os auxiliares de banco. A1 e A2 inverteram a prioridade do centavo restante e detectaram a alteração na aula 03. A3 demonstrou que, ao reaproveitar a pasta da aula 03 para a 02, o compilador ainda lia o terceiro arquivo. Na bancada com Npgsql e bancos separados, executei sucesso, falha e recuperação da 11 em A1, da 14 em A2 e da 15 em A3. Conferi em SQL três movimentos com duas pernas e soma zero em cada banco. Por conta, na ordem do identificador, encontrei `1000,-1000,0`, `1000,-400,-600` e `1000,-200,-800`.

Todos observaram que a validação já restaurava os dados antes da consulta das aulas 10 e 11. Repeti a falha imediatamente antes da inspeção nas duas aulas e mostrei a recuperação. No banco, vi a segunda cobrança `sopa-outra` desaparecer. Na 11, a condição de três registros falha antes da contagem de órfãos. Uma consulta independente localizou `bolo` e `volta` sem movimento e nenhum depois da recuperação. Na 05, conferi D, D, C antes da recuperação e D, C, C depois. Na 06, identifiquei o recibo `teste` que motiva o capítulo seguinte.

## Retorno à referência

Acrescentei uma rodada técnica com três agentes. Conferiram a montagem, os pagamentos e a origem de cada valor da conciliação.

- O programa recusa uma pasta ocupada ao receber `DESTINO`. Na contraprova, um único arquivo oculto bastou para recusar a pasta com código 2 e preservar o conteúdo anterior. A aula 01 usa uma pasta nova e identifica o mesmo comando `m` nos dois caminhos de montagem.
- A aula 09 agora usa a mesma convenção de prova das demais. Ao mudar a chave da carga em uma cópia, vi a mensagem específica e o código 42.
- A aula 14 distingue os três conjuntos, identifica o lado ausente e mostra a contagem de divergências por caso. O terceiro revisor observou que trocar as colunas preservaria as chaves. Ampliei as verificações de saída em 14 e 15 e troquei intencionalmente as duas colunas numa cópia. Os dois testes recusaram a inversão. Os três revisores voltaram ao validador corrigido sem outra pendência substantiva.

## Segunda leitura independente

Três novos agentes partiram das páginas `6f46a62d04cf`, sem a tentativa anterior, o projeto ou o pacote. Cada montagem congelada reproduziu os 27 arquivos. Os três fizeram a prova de falha e recuperação das aulas 01 a 04 em cópias sem Npgsql. Dois também conferiram as 1.010 combinações de divisão. Repeti no PostgreSQL os ensaios separados de 11, 14 e 15, um por agente, com os mesmos movimentos e saldos da fase A. Na venda de 250, confirmei os 750 restantes.

- **B1.** A aula 02 usa entradas fixas. Mostrei onde acrescentar a prova de três formatos e como provocar a falha trocando 120 por 12. No fechamento, repetir a aula 13 recriaria os dados. A consulta da janela de saldo agora usa o próprio diário da 15.
- **B2.** A prova da aula 02 exige que o zero à esquerda seja aceito e a terceira casa decimal seja rejeitada, mesmo quando é zero. Retirar os zeros finais antes de contar as casas fez o teste falhar. Separei a disputa pelo saldo da repetição da chave entre as aulas 08 e 09. Em 14, omitir a impressão de `b` preservou as três contagens e foi recusado pela nova prova de saída.
- **B3.** O papel da aula 12 só consultava a visão. Agora confere também a venda de suco nas duas tabelas. Retirar as leituras diretas permitiu consultar a visão, mas a consulta seguinte gerou o SQLSTATE 42501. Com a concessão correta, o mesmo papel leu a venda de 200 e o saldo de 800. A alteração e a exclusão ficaram bloqueadas. Na aula 03, a troca de prioridade identifica o primeiro caso com total de 10.001 e duas pessoas.

Os três voltaram aos sete textos alterados e refizeram as montagens em cópias. Mudaram três arquivos C# e o validador. Comparei os 27 arquivos de cada revisão com a montagem final e preservei as originais. Esclareci nas aulas 03 e 12 quando restaurar os 46 casos originais e onde ler o código do PostgreSQL.

## Conferência da edição local

As três releituras confirmaram a ordem dos exercícios e a consulta do código de saída com `echo $?` logo depois do comando, sem outro achado relevante. As páginas finais começam por `4fac93943eb1`. Conferi a sintaxe de 35 blocos de terminal, 69 destinos locais, o conteúdo e as permissões do pacote reconstruído a partir do manifesto e o inventário dos seis recursos. O SHA-256 do pacote começa por `30f4d5412408`.

O ensaio do pacote detectou a troca de prioridade do centavo, a retirada da guarda no estorno e a ausência da última aula. Em seguida, passou pelas quinze etapas, cada uma com sucesso, falha esperada e recuperação. Ao mudar o isolamento da consulta para leitura confirmada, a segunda leitura mudou de 1.000 para 900 e a prova parou como previsto. Depois de restaurar o isolamento, consultei o extrato da aula 15 no próprio banco. Vi a carga de 1.000, a venda de 700 por Norte e a cobrança final de 100. O saldo passou por 1.000, 300 e 200.

A reconstrução por agentes complementa a leitura humana, que não foi realizada nesta rodada. O ensaio usa dados de estudo, sem operação financeira real. Revisão local, sem envio ou ativação.
