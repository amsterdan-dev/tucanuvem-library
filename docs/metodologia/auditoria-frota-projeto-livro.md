# (32/34) Frota · Kubernetes para aplicações .NET

A base local é `11ccc8d`. A revisão começou pelo [projeto](../../books/csharp/frota/project/README.md) e depois passou à [edição](../../books/csharp/frota/pt-br/Sumário.md). O laboratório completo requer um nó K3s privilegiado em máquina descartável. Nesta rodada usei uma aplicação real em um contêiner sem rede e simulei as respostas do Kubernetes. Os números históricos de um cluster anterior continuam identificados como resultados daquela edição.

## Projeto, primeira fase

O primeiro trio revisou a API, a implantação e o coletor. Compilei o cliente e a aplicação. No servidor .NET, testei as placas Praia e Museu, a mudança de edição, o 404 da rota errada, o encerramento e os efeitos dos marcadores de espera e travamento. Durante a espera, a vida continuou com 200 e a prontidão caiu para 503. A revisão ruim também ficou fora de prontidão. A aula 9 agora exige sucesso de uma consulta direta à vida do pod retirado antes de desfazer a falha. A contagem de reinícios sozinha não excluiria uma falha ainda abaixo do limiar.

Reproduzi uma aprovação incorreta do coletor. Com três respostas antes da intervenção, duas perdas durante e cinco acertos finais, a regra inicial aceitava 20% de perdas sem uma única leitura útil durante a mudança. A nova regra separa tentativas inteiramente dentro da janela e exige ao menos uma resposta válida ali. Registrei a coleta vazia como inconclusiva e acrescentei os dois casos ao teste sem cluster.

## Projeto, segunda fase

O segundo trio distinguiu a espera pela candidata bloqueada da reversão. Na aula 14, a coleta geral começa antes da mudança, mas os sucessos da janela de recuo só contam a partir da aceitação da ordem de reversão. A lista de destinos finais deve ser igual à inicial. Na 12, o nome retirado deve desaparecer e o outro permanecer. Ao rever a alteração, os agentes detectaram uma segunda leitura da lista que poderia discordar da anterior. O comparador e o coletor passaram a consultar os mesmos registros, cada um com exatamente dois destinos.

A conferência com respostas simuladas percorreu as 14 sequências, verificou o código 42 do erro previsto da aula 1 e rejeitou quatro desvios. Foram eles a ausência de vida no pod retirado, a troca das duas identidades na manutenção, a substituição de uma réplica no recuo e a falta de sucesso durante a mudança. Conferi ainda seleção por rótulo, portas, limites de substituição, configuração, sondas e orçamento de interrupções nos arquivos YAML. As duas composições passaram pela leitura de configuração. A receita editorial ganhou a opção `--sem-cluster` para testar o pacote, o coletor e as transcrições sem subir o nó.

## Livro, primeira fase

Três estudantes simulados receberam só as 16 páginas. Cada um montou os 31 arquivos. Comparei conteúdo e execução com a montagem manual e o pacote. Distribuí as 14 aulas pelas três cópias, com o cliente e o nó simulados. Os agentes mostraram como uma aula ausente escapava do curinga, como uma variável já carregada podia manter Museu depois da interrupção e como os marcadores de falha podiam sobreviver no pod. Enumerei os 14 arquivos, explicitei a verificação do contexto Docker e a recuperação de Praia, acrescentei a limpeza de saída e ensinei a localizar o pod marcado. A ausência da aula 7 interrompeu a nova verificação. Diferenciei ainda as respostas observadas da identidade das réplicas, o reinício da sua provável causa e a prontidão da previsão do código HTTP.

Com duas réplicas iniciais chamadas `linha-a` e `linha-b`, o coletor permitia intervir depois de receber respostas de `linha-x`. Agora recusa essa série antes da mudança. A falha simulada com código 27 depois de três respostas válidas conservou o código e imprimiu a contagem parcial, com o resultado marcado como inconclusivo. A resposta de uma edição ruim ganhou categoria própria. A aula 14 orienta a conferir o estado e recuperar o laboratório sem injetar outro erro.

## Livro, segunda fase

Mais três reconstruções coincidiram nos 31 arquivos e passaram pela divisão das aulas. Os leitores reproduziram um erro de interpretação do Bash. Na aula 12, a comparação da lista de destinos depois de uma recusa aceitava uma consulta que já tinha impresso os dois nomes e falhara depois. Na seleção da candidata das aulas 13 e 14, o teste de nome preenchido ignorava o erro de consulta dentro de uma condição.

Separei captura de resultado e comparação nas aulas, na conferência inicial e na reversão. Os predicados de espera verificam o estado do comando. Testei uma sequência normal, saída parcial com código 17, repetição do nome ou duas candidatas e retorno ao estado normal. Antes ambas as decisões aceitavam as quatro séries. Depois aceitaram só a primeira e a última. Os estudantes confirmaram também a necessidade de explicar como retomar a aula 7. Acrescentei a sequência e indiquei a recuperação manual da aula 14 a quem parou na 13.

## Livro, nova leitura

Um terceiro trio montou outras três árvores completas. As cópias foram comparadas e testadas com as 14 aulas distribuídas. Dois agentes viram o estado Git e o resumo de arquitetura do leitor antes da orientação de isolamento. Nenhum deles usou a solução, o pacote da obra ou a tentativa de outro estudante. Os três apontaram a diferença entre uma passagem da aula 6 e a montagem de `ensaio`. Conservei a forma que confere o sucesso das consultas e passei a comparar também as duas transcrições repetidas no teste editorial. As aulas 5 a 7 passaram a indicar a preparação específica se o estado da bancada tiver sido descartado. A 12 passou a exibir os dois nomes originais e o motivo verificado da recusa.

Os três agentes releram as quatro páginas alteradas. Cada cópia revisada coincidiu com os 31 arquivos finais, incluindo as permissões de execução. Repeti a conferência do pacote, dos blocos, da sintaxe, dos vínculos locais, do inventário e do comportamento da aula 12 com o cliente simulado. Os nomes iniciais e finais e a recuperação apareceram como previsto. Não restou achado relevante no recorte exercitado. A montagem e os ensaios não medem a aprendizagem de leitores humanos, o tempo de uma troca real nem o comportamento efetivo do agendador, das sondas ou da rede no K3s. Revisão local, sem entrega remota.
