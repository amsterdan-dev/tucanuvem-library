# (19/34) Ingressos · CQRS e Event Sourcing com C# e PostgreSQL

Revisei o [projeto de referência](../../books/csharp/ingressos/project/README.md) da base `f58b3a8` em duas fases técnicas de três revisores. Depois conferi o livro em português a partir do [sumário](../../books/csharp/ingressos/pt-br/Sumário.md). As bancadas usaram Docker, SDK 10.0.405, PostgreSQL 18 e sessões fictícias.

## Primeira fase técnica

- **Comando ou evento.** O nome do campo que solicita um cancelamento é `cancelar`. Com `cancelada`, nome usado no histórico, a API ignorava a intenção. Na sessão vazia, o restante do pedido descrevia uma reserva válida. O teste novo esperava 400 e recebeu 200. Agora a API recusa campos desconhecidos no JSON de entrada. O campo errado gera 400 e a tentativa correta de cancelar a compra inexistente gera 409. As duas deixam o histórico vazio. Essa regra mais restritiva exige coordenar novos campos com os consumidores do laboratório.
- **Reserva sem operação.** Inscrevi no banco de provas uma segunda reserva com `Guid.Empty`. O avanço de uma fila só de reservas publicou o mapa que a reconstrução recusava. A leitura de `Linha` agora valida o identificador nos dois formatos. Os dois caminhos rejeitam o mesmo dado e conservam o mapa anterior, com a versão 1 e o lugar 3 ocupado.
- **Retomada.** O roteiro da etapa 07 saiu com 127. A montagem não incluía o script nem a saída persistente. O extrator também precisa consultar a referência para validar a última aula. O manual agora fornece os caminhos necessários, deixa o arquivo local de chaves fora da montagem e para se a extração falhar.

Com o código antigo, os 50 testes já existentes passaram e os dois novos falharam pelos motivos previstos. Com as correções, passaram os 52.

## Segunda fase técnica

O revisor dos comandos confirmou a segunda via após a revenda. O de consistência encontrou uma leitura direta que aceitava uma liberação da cadeira certa em nome da compra errada. `Bilheteria.Ver` agora confere as regras de escrita antes de calcular a disponibilidade sobre os mesmos fatos. Ao retirar apenas essa chamada, `ReparoTests.DesfazPrimeiraLinha` perdeu a exceção prevista. Depois da restauração, passaram os 52 casos.

A revisão operacional apontou que `RepeticaoTests` só existe a partir da aula 7. A receita comum usa `./m test` e reserva o filtro para as etapas que o possuem. O bloco instala o encerramento depois de iniciar a bancada. Na validação completa, as montagens de código e testes são explicitamente de leitura. Os nomes dos projetos de ensaio usam identificadores exclusivos. A conferência do restauro verifica o resultado de cada leitura antes de comparar as assinaturas.

Os três revisores conferiram os ajustes. A leitura da sessão ainda precisa decodificar todos os eventos. Um envelope ilegível posterior ao pedido pode impedir a emissão de uma segunda via anterior. A aula 7 distingue essa condição da verificação de posse até o ponto do recibo.

Na prova de rede, duas APIs disputaram o mesmo lugar. Recebi 200 e 409, repeti a operação vencedora no outro guichê, liberei e vendi de novo. A terceira API começou com o histórico restaurado e sem projeção. O mapa refeito chegou à versão 3, com os lugares 1, 2 e 4 disponíveis. As assinaturas dos três eventos conferiram antes e depois. O ensaio usou um nome de bancada e uma sub-rede próprios. A restauração foi lógica, no mesmo cluster temporário.

## Primeira leitura independente

Três agentes começaram pelo sumário `78cbff4da525` com as 13 aulas em português. Cada um transcreveu os 36 arquivos e aplicou 40 substituições únicas. Congelei os resultados antes de comparar com a referência. Todos coincidiram. Compilei cópias das três entregas e rodei os 52 casos em cada uma. A validação editorial montou as etapas em ordem, executou 365 casos contando repetições e detectou os 19 defeitos então previstos.

- A1 testou a posse da cadeira após a revenda e a passagem de argumentos dos atalhos. Observou que o contêiner da aula 4 ainda montava a pasta inteira quando o aluno começava a preparar a aula 5. Agora a orientação é encerrar a bancada antiga e conferir se a lista de contêineres ficou vazia antes de gerar os dados de acesso do exercício.
- A2 removeu a confirmação da dona, observou a liberação indevida e recuperou a regra. Apontou que os mapas do capítulo 11 tinham versões diferentes. Os lugares livres coincidiam, mas a versão e o saldo já permitiam deduzir quantas reservas e liberações aconteceram.
- A3 reproduziu o problema do identificador vazio em uma cópia e recuperou a recusa. Também conferiu o cancelamento sem a compra correspondente.

Os três apontaram os totais antigos do sumário. Ajustei as aulas 12 e 13 para 47 e 52, respectivamente, e corrigi o título das quatro provas de recuperação. A validação agora compara os totais do sumário com a sequência usada na execução. Recusou a lista anterior e aceitou as 13 contagens corrigidas.

## O que o mapa não conta

Parti de duas sessões na versão 4, ambas com quatro lugares livres, duas reservas e duas liberações. Em uma delas as duas vendas ocorreram antes da primeira liberação. Na outra, alternamos venda e liberação. O teste HTTP confirma que o primeiro pico é 2 e o segundo é 1. Substituí o cálculo do pico pelo saldo final e depois pelo total de vendas. O primeiro erro falhou na sessão com sobreposição. O segundo passou nessa sessão, mas falhou na alternada.

A revisão técnica conferiu as duas provas, o sumário e a retomada. Verifiquei no Docker que a opção de leitura sobre `/work` deixava as montagens aninhadas de código e testes graváveis. O arquivo `compose.prova.yaml` usado pelo manual fornece os arquivos necessários sem a pasta inteira do projeto. A conferência do modo efetivo registrou `ro` em `/work/src` e `/work/tests`. O serviço normal de desenvolvimento continua permitindo edição.

Na retomada da aula 6, o filtro de repetição inexistente retornou 8. Com a suíte daquela etapa, os 26 casos passaram. A extração repetida recusou a pasta existente com retorno 1 e preservou o arquivo de controle.

No ensaio do comando definitivo da etapa 07, os 30 casos passaram. A nova extração recusou a pasta existente e deixou ali o arquivo de controle. Para esses ensaios de retomada, usei identificadores exclusivos, rede própria e sem publicação da porta no host.

O ensaio de transição usou o serviço da etapa 4 com apenas a identificação do usuário local. Encerrei a bancada, confirmei a ausência de contêineres e a preservação do perfil. Na primeira tentativa, a configuração do gerenciador de ensaios desativou a leitura automática do arquivo de ambiente e o banco da etapa 5 não iniciou. Repeti com o arquivo gerado pelo próprio exercício em uma pasta nova. O serviço passou a enxergar apenas a variável que precisava, sem montar o arquivo e sem receber a variável administrativa. Os quatro testes do banco passaram.

## Segunda leitura independente

Três novos agentes começaram pelo sumário da edição `b12707fa4936`. A transcrição somou 36 arquivos e 40 substituições por pessoa. Após preservar as tentativas, conferi os bytes de cada arquivo. B2 marcou também `scripts/rede.sh` como executável. A execução por Bash independe dessa diferença. Os 52 testes passaram em cada uma das três reconstruções.

- B1 conferiu o cancelamento antigo, os atalhos e o retorno às aulas iniciais. O sumário passou a indicar uma pasta separada, sem o arquivo de ambiente, e um nome de projeto próprio para revisitar uma aula. Isso evita remontar a pasta com as chaves do banco no serviço das primeiras aulas.
- B2 conferiu o cancelamento e apontou a diferença entre uma posição futura e uma lacuna na fronteira do corte histórico.
- B3 trocou a comparação do pedido pela comparação da operação, conseguiu uma segunda via indevida e recuperou a recusa. Também reproduziu a ambiguidade do corte.

Numa prova adicional com PostgreSQL, gravei as posições 1 e 3 em uma sessão fictícia. A consulta HTTP até 2 devolveu 404 porque só leu o evento 1. Ao incluir o 3, o balanço rejeitou a sequência. Depois de inserir o 2 em `provas`, a consulta até 2 devolveu o mapa da versão pedida com os lugares 3 e 4 livres.

A explicação final também trata a posição 4 com a sequência ainda incompleta. Conferir se a lista termina antes do pedido só faz sentido depois que a validação passa. A lista 1, 3 falha antes dessa comparação. A releitura distinguiu a detecção da lacuna do alcance limitado de um 404.

O único arquivo ensinado que mudou entre as duas montagens foi `TempoTests.cs`, usado da aula 11 em diante. Repeti essas três etapas com 42, 47 e 52 aprovações e oito falhas provocadas, incluindo o novo cálculo errado do pico. As demais mantiveram os mesmos programas. Na releitura final (`bccbd1e66959`), os três agentes confirmaram a retomada e os limites do corte, sem outras pendências relevantes. Os blocos permaneceram iguais aos da segunda leitura. Conferi 38 blocos de terminal e 27 destinos locais.

A comparação usou agentes com transcrição assistida por scripts. A imagem da aula 7 ficou fora da entrada de texto. O seu destino existe e a sequência da segunda via foi verificada por código e exercícios. Não houve leitura-piloto humana, carga de produção ou publicação.
