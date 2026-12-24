# Resma · reconstrução da mesa de orçamentos

[Memória](memoria.md) · [Planejamento](../planejamentos/resma/README.md) · [Sumário](../../books/csharp/resma/pt-br/Sum%C3%A1rio.md) · [Referência](../../books/csharp/resma/project/README.md) · [Regra de montagem](montagem.md#parecer-que-libera-a-entrega)

**IA generativa em aplicações ASP.NET Core**, 1ª edição, pt-BR, 24/12/2026. Obra nova, capítulos 01 a 40, desenvolvimento em conjunto com a referência. Bases de partida do acervo `6185b01` e do leitor `37fe7e2`. Os exemplos pertencem à Tucanuvem. A mesa, as empresas, os compradores, os preços, o calendário e os documentos são fictícios.

## O que se pode conferir

As três turmas receberam separadamente um sumário e quarenta capítulos, em destinos vazios, com editor, Bash e Docker. Cada estudante é um agente novo sem histórico herdado. A entrada não continha a capa, o CSV do planejamento, a solução, o Git ou os relatórios. As ferramentas de desenvolvimento ficaram em contêineres. O host compartilhado precisou de nomes e sub-redes temporárias explícitas, sem compartilhamento de bancos. Em vez de abrir portas públicas, as provas também puderam consultar os serviços pela rede interna do ensaio.

A identificação das páginas usa `sha256sum *.md | sha256sum` dentro de `pt-br`, em ordem de capítulo, com o sumário por último. A capa é conferida em separado. Cada registro abaixo resume a tentativa do estudante. As provas da coordenação ficam em outra seção.

| Rodada | SHA-256 das listas de páginas |
| --- | --- |
| Diagnóstico | `e4456f4f4f7c565b15fec1c8500c247d79aafe331459e064b3d2d104778772d0` |
| Primeira confirmação | `260e9c91359a29038e763d26d69c0efffd38e3d242acea8d9d93501717fe25bc` |
| Confirmação após ajuste de ordem | `b85f83d39da20d479b6cbb89f0f79227edcef0b66f0737f50603d85457d6ac8f` |

## Diagnóstico

| Agente | Percurso e primeira dúvida | Previsão, falha e recuperação |
| --- | --- | --- |
| aluna_ordem | Os 208 blocos encaixaram em ordem. Reproduziu a mudança de 01 para 02, o erro de embalagem, as 80 chamadas, a tela, o HTTPS e o recibo restaurado. A primeira ação impossível como escrita apareceu no 26. | A ficha salva com conferência voltava desmarcada. O banco registrava verdadeiro. Salvar de novo sem tocar produzia 422. Marcar de novo recuperava 13800. A oficina acrescentou uma contraprova própria aos 32 testes. |
| aluno_decisoes | Montagem integral e Chromium a 320 px. Recusou somar o conteúdo de três caixas como trinta unidades de venda. Experimentou guardar uma, duas e três resmas em edições sucessivas da mesma ficha. | Na terceira proposta, viu diferença de 6000 em vez de 3000. O instante empatou. Também desligou o modelo e obteve 503 com edições manuais preservadas. O histórico não continha uma leitura incompleta nesse caso. |
| aluna_recuperacao | Sem lacuna de transcrição ou geração. Examinou interrupção durante a aprovação e fez a conferência manual com provedor desligado. | Sem transação, `Fluxo.Turno` encontrou um recibo depois da falha e a asserção de coleção vazia falhou. Com a transação restaurada e outro banco, 30/30 até o 39 e 32/32 com a oficina. O reenvio devolveu o mesmo recibo. |

Os estudantes transcreveram arquivos e trocas por automação, com geração de solução, manifesto, locks e migrações pelo SDK. A leitura das respostas durante a transcrição não equivale a resolver o capítulo 40 às cegas. As variações e as falhas induzidas foram verificadas em separado.

## O que mudou antes da segunda turma

- No 14, a caixa da página renderizada passou a refletir o valor persistido. O 26 pede conferência após a gravação. O 30 recarrega a página e verifica o estado da caixa.
- No 26, a foto comercial anterior é escolhida pela revisão de edição mais alta e então pelo instante. O 29 compara três documentos com relógio parado. A diferença entre o segundo e o terceiro é o preço de uma caixa. O teste ainda simula dez caixas sugeridas, grava a correção e examina o histórico sem expor a conversa.
- O 29 separa resultado recusado pelo separador de interrupção sem resultado. O 31 retoma a operação com o modelo desligado. A mesa reaberta com recibo lê o preço e a data do documento aprovado e encerra a edição. Voltar o relógio na integração conserva os 141 reais da aprovação.
- A integração propaga o cancelamento do teste. A revisão esclarece as primeiras experiências com o modelo, banco, itens, recuperação e tempo limite. O sumário associa dúvidas a documentação primária. A operação local usa somente dados de treino.

## Confirmação

| Agente | Resultado da primeira confirmação | O que inferiu ou variou |
| --- | --- | --- |
| confirma_sequencia | 30/30 na aplicação e 32/32 com a oficina. A tentativa de trocar o nome do banco na jornada do navegador foi recusada como previsto. Com banco `provas` isolado, o Chromium a 320 px passou. | Usou o papel do migrador, restaurou o banco e reproduziu a edição manual com 503. Acrescentou verificação própria da quantidade em relação ao trecho da limpeza. |
| confirma_decisoes | 30/30, mais a oficina com quatro testes próprios, 36/36. Repetiu o caso do 26 após mapear a rota. Com 3000, 6000 e 9000, o terceiro aumento foi de 3000. Sem o modelo obteve 503, salvou à mão, recusou a versão antiga e recuperou o recibo. Refez a restauração. | Separou o novo arquivo de propriedades dos dois arquivos gerados no 01. Tratou o exercício antes da rota no 26 como previsão. Na variação, recusou quantidade incompatível com a expressão de compra mesmo depois de confirmação. |
| confirma_retomada | 30/30 com banco. Na cópia da resolução e da variação, 32 acertos e integração reservada para a base descartável. Observou o erro da primeira consulta à tabela de histórico e confirmou sete migrações nas duas bases. | Descartou o corpo da primeira aprovação, reenviou a intenção e recuperou um único recibo. Variou o exercício para peças de roupa e remessas. |

### Por que houve mais uma confirmação

A segunda leitura mostrou que o exercício de três revisões pedia uma operação antes de existir a rota. O cálculo já era reproduzível ao final do capítulo. Para que um iniciante também encontre a ordem sem adivinhar, deixamos a previsão no início e o ensaio em outra ficha depois da migração e da chamada de exemplo. No 01 distinguimos o arquivo novo dos dois gerados. Nos capítulos 03 e 11 esclarecemos os diagnósticos observados no Linux e no primeiro banco. No 38 distinguimos a pasta que compila a r3 da pasta que mantém a entrega e seus volumes. A sequência dos blocos de arquivo, o código, as dependências e os testes permaneceram idênticos. Entregamos as 41 páginas revistas a três novos agentes, sem resultados anteriores.

| Agente | Resultado com a edição final | Variação e recuperação |
| --- | --- | --- |
| leitura_final_ordem | Sete migrações, quatro composições e 30/30 na integração. Identificou a antecipação do histórico no 28 e demonstrou o efeito de omitir também a avaliação gravada no 34. Restaurou a solução e conferiu a trava. | No 40, escolheu criar sua própria solução com duas provas. Identificou a quantidade pelo pedido expresso, recusou o oito da vistoria e comprovou duas origens de 72000. |
| leitura_final_decisoes | Solução, manifesto, três locks, sete migrações, 30/30 e um recibo de 14100. Na oficina, distinguiu a resolução da página do controle adicional. | A proposta de oito com trecho de três foi recusada. Corrigiu só a quantidade e obteve 34 sucessos na cópia sem integração. Experimentou outro contrato e um total de 54000 por duas causas. |
| leitura_final_recuperacao | Testou o erro de fator dez e restaurou a conta. Sete migrações, 30/30 na integração, uma aprovação e um recibo de 14100. | Resolução comentada mais uma prova que exige uma única linha de limpeza com quantidade e local explícitos. 33 sucessos na cópia sem integração. |

Os três chegaram à integração e ao exercício de transferência sem receber código do acervo. O foco desta última passagem foi a ordem da construção, a geração pelo SDK e a execução com PostgreSQL. Os pesos, o navegador e as imagens foram testados em outras passagens. As variações representam diferentes escolhas para o problema aberto. As resoluções já eram visíveis no material entregue.

## Confronto de arquivos e execução

O confronto usou cópias das entregas congeladas, sem suprir arquivos da referência. Compararam-se nomes relativos, bytes e bits de execução, inclusive `m` e os três scripts de entrega. A oficina do 40, quando separada, fornece o próprio `Manutencao.cs` do estudante. O README e a licença da distribuição ficam fora da transcrição. Os 20 arquivos gerados compreendem solução, manifesto da ferramenta, três arquivos de dependências travadas, sete pares de migração e metadados e um snapshot. Somente os 14 algarismos de data de cada prefixo de migração e do atributo `Migration` correspondente foram normalizados. A primeira turma produziu 84 arquivos ensinados mais 20 gerados por tentativa, todos equivalentes à edição inicial. A confirmação percorreu 217 instruções de arquivo, com 85 criações, seis reescritas e 126 substituições. As três entregas da primeira confirmação e duas da última coincidiram nos 105 arquivos, incluindo a resolução comentada do 40 em cópia irmã. Em `leitura_final_ordem` os 104 arquivos da aplicação, scripts e testes até o 39 coincidiram. O arquivo de manutenção é a solução própria do exercício aberto. A coordenação examinou o código e executou a variação do estudante. Ela cobre o mesmo contrato, recusa uma quantidade divergente do trecho e diferencia as duas causas de 72000. Nenhuma solução foi substituída para fechar a comparação.

Em cópias isoladas, a coordenação conferiu cada entrega em SDK 10.0.405, com banco `provas` novo por execução, PostgreSQL 18 com pgvector e ambiente Development. O primeiro grupo preserva os avisos xUnit1051 da primeira revisão. O segundo inclui o ajuste. Os comandos internos foram estes.

```bash
dotnet restore --locked-mode
dotnet build --no-restore
dotnet run --no-build --project tests/Resma.Tests
dotnet run --no-build --project tests/Resma.Avaliacao -- gravado
```

As três cópias de diagnóstico passaram em 32 testes cada, sem omissões. As seis cópias das duas confirmações também passaram nos 32 testes cada, com zero falhas, omissões e avisos de compilação. A coordenação inclui na cópia da distribuidora os dois testes da respectiva oficina e mantém separadas as demais experiências autorais. O placar gravado exigiu 22, 31, 24 e 22 em 40 pedidos.

## Provas da coordenação na referência

| Trecho | Experimento e evidência |
| --- | --- |
| 01–05 | Do arquivo editado ao processo reiniciado, 01 → 02 → 01. Multiplicar peças pelo preço de caixa resultou em 600000 em vez de 60000. Restaurar a quantidade vendida recuperou os testes. |
| 06–10 | Com Ollama e `qwen3:0.6b` reais, as 80 chamadas em 40 pedidos reproduziram o placar gravado. Acertos exatos de 22 pela regra, 31 pelo dicionário, 24 pelo pedido direto e 22 com exemplos. No caso 39, dez resmas dentro da caixa viraram dez caixas. Não há licença para aceitar a quantidade sugerida automaticamente. |
| 11–15 | Aplicação de migrações e leitura por processo novo. Com sessão de Clara, a ficha abriu. Com Bia, a mesma chave retornou 404 até a criação na outra empresa. Nara recebeu 403 ao escrever. Sem proteção de formulário, 400. Integração do 15 com 16 testes. |
| 16–20 | `qwen3-embedding:0.6b` gerou vetores de 1024 componentes. Na experiência, uma caneta apareceu antes do papel. A geração B parcial com dois registros foi recusada. A conclusão permitiu ativar B e voltar a A. Conferência do recorte por empresa no banco real. |
| 21–25 | Resposta apoiada em aurora2, inclusive com erro de grafia na geração. Uma chamada aceita à ferramenta indicou saldo 15. O cálculo de dias úteis e o horário de corte permanecem em C#. |
| 26–30 | Com relógio controlado, 13800 → 14100 exigiu outra conferência. Duas conexões com a mesma intenção resultaram em 201 e 200, um recibo e um evento. Em Chromium de 320 px, edição durante resposta atrasada, teclado, reabertura e isolamento entre duas sessões. A resposta tardia do navegador é interceptada. A integração usa dublê, HTTP no servidor de teste e PostgreSQL real. |
| 31–35 | Com OpenTelemetry, inserimos 800 ms na ficha e depois na inferência. O histograma registrou 805,7 ms na ficha no primeiro ensaio e cerca de 2 ms na ficha no segundo. O acumulado de quatro passagens pela inferência no segundo superou 3200 ms. O marcador fictício do pedido não apareceu nos logs da aplicação ou do coletor. No lote C real, leitura direta com dois acertos e dois erros críticos, exemplos com quatro acertos. Quatro pedidos são insuficientes para decidir a adoção. |
| 36–39 | Imagem final, usuário 1654, runtime ASP.NET 10.0.16, sem SDK e com arquivos estáticos. Ensaio local de HTTPS até Kestrel. Interromper o banco conservou a vida do processo e retirou a prontidão. Reiniciar recuperou a prontidão. Reenvio no plantão e cópia restaurada em outro volume com quatro contas e um recibo da Aurora de 13800. No recuo r2 → r3 → r2, a migração acrescentou uma coluna anulável. A r2 voltou a ler por HTTPS ambas as fichas e seus recibos, inclusive o criado em r3. Uma terceira aprovação confirmou três recibos e 41400 centavos na mesma base. |
| 40 | Três serviços a 9000 dão 27000. Oito da Brisa e três da Serra têm total 72000 por causas distintas. Comparar quantidade, empresa e unitário detecta a diferença. |

### O que foi refeito em diretórios limpos

A primeira passagem de produção acompanhou cada mudança de código. Os ensaios de banco nos capítulos 15, 18, 27, 28 e 29 da primeira passagem deram respectivamente 16, 18, 28, 28 e 28 sucessos, sem omissões. As páginas finais passaram por nova transcrição em oito diretórios vazios, um por fim de parte. A coordenação usou as migrações da referência até o respectivo estágio, criou as soluções no SDK e executou `dotnet build` e `dotnet run --no-build --project tests/Resma.Tests` sem conexão de integração. Não houve falhas ou avisos de compilação.

| Até o capítulo | 05 | 10 | 15 | 20 | 25 | 30 | 35 | 40 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Testes aprovados | 4 | 10 | 15 | 18 | 26 | 27 | 29 | 31 |
| Integração reservada para o banco de prova | 0 | 0 | 1 | 1 | 1 | 1 | 1 | 1 |

Na partida da referência pronta em pasta com espaços, um diretório sem metadados de compilação exigiu restauração de pacotes antes de usar o EF. A primeira migração completa em banco vazio também reproduziu a recusa 42501 na criação da extensão. O percurso do livro já ensinava o preparo no 18. O README agora antecipa a restauração e o comando do administrador para o banco local, mantendo o migrador com permissões limitadas. No novo ensaio, usamos uma pasta com espaços e banco vazio, com o cache de dependências já obtido. A preparação criou a extensão. Contamos sete migrações e quatro identidades. `./m modo manual` abriu a entrada e respondeu “Mesa aberta · 01”. Após `./m parar` e `./m banco`, as quatro contas permaneciam. Uma ação desconhecida retornou 2. O observador de arquivos em Linux avisou sobre o caminho do manifesto de ativos estáticos com separadores mistos. A aplicação respondeu. O capítulo 03 orienta a conferir o processo e reiniciar se a recarga automática falhar. O primeiro acesso à tabela de histórico do EF em base vazia pode registrar a consulta malsucedida antes da criação. O capítulo 11 mostra como conferir o resultado da migração.

Na versão final, testamos também o que aconteceria ao pular a regressão gravada do 34. Usamos o lock do avaliador gerado no 10 com os fontes do 35. Restaurar só o projeto de testes deixou essa dependência indireta desatualizada. A tentativa travada devolveu NU1004. Sem modelo, executar a avaliação gravada do 34 gerou um lock idêntico ao da referência e a restauração travada passou. O 28 antecipa o uso do histórico ao perder uma aba. O exercício desse capítulo opera com a intenção conhecida. A tela do histórico chega no 29. O README da distribuição esclarece esses dois pontos. São lembretes dos passos existentes, sem mudança no percurso, nos comandos ensinados ou na versão das páginas.

A execução rápida sem banco pode omitir a integração. O serviço `livro` de `compose.editorial.yaml` exige zero omissões. O navegador, os pesos reais, a observabilidade e o ensaio de implantação não rodam nesse serviço. As avaliações com modelos dependem da versão e do ambiente. Nenhum dos ensaios mede o ganho de tempo de uma equipe real.

## Decisão

A edição identificada na confirmação está liberada para entrega. As seis tentativas são assistidas por agentes. Não houve piloto com pessoas. A montagem não mede a experiência de um iniciante sem assistência. A avaliação da IA diz respeito ao corpus de treino e ao ambiente descritos. O exemplo encerra a operação na aprovação interna. Não envia a proposta ao comprador, não reserva itens e não substitui requisitos de operação com dados reais.

A revisão técnica inclui o projeto final, a imagem, os avisos de licença e o inventário. Conferimos 35 capas e as 16 referências externas da seção de consulta. O cartão e a leitura foram examinados com os dois temas, mouse, foco, toque, redução de movimento e tela estreita. A aprovação da imagem do leitor incluiu interrupção e retorno do armazenamento em cópia de laboratório. O leitor [2503e5b](https://github.com/amsterdan-dev/tucanuvem/commit/2503e5be401d2e05f8be55e1b53d047c68ed02de) passou nos 81 testes da prévia e em 11 verificações do Chromium. `./m validar --livro resma` confirmou a integração de 32 testes e o placar. A última revisão alterou somente a explicação em cinco capítulos e a ordem de um exercício, sem alterar os arquivos ensinados. `./m publicar-livros --simular` incluiu 35 edições, 664 páginas, 2898 links internos e 227 recursos. A versão local da simulação foi `b137d01c97c81f8a784b984dfc216ee2f85eb45d88a41796a820beec516fee9d`. O pacote completo possui 892 objetos. A entrega incremental é medida separadamente. O leitor publica os capítulos e a capa. O diretório do projeto continua separado no GitHub. O ensaio local da mesa não instala um serviço de orçamentos em produção.
