# (21/34) Encontros · MyMeetings e monólito modular com DDD

Parti da base local `e54b1af`. A [referência modernizada](../../books/csharp/mymeetings/project/README.md) conserva o histórico de MyMeetings. A [edição em português](../../books/csharp/mymeetings/pt-br/Sum%C3%A1rio.md) constrói o Encontros com os recortes de cada capítulo. Testei cada aplicação em pastas e bancos de estudo separados.

## Primeira fase técnica

Três agentes revisaram domínio, transporte entre módulos e experiência com o cliente. A suíte da referência anterior passou em 291 testes de 17 conjuntos. As verificações adicionais expuseram problemas fora daquela cobertura.

- **Último anfitrião.** O papel era alterado antes da recusa. Uma remoção ou desistência ainda podia esvaziar a lista de anfitriões e liberar uma vaga. Passei a conferir os demais anfitriões ativos antes de qualquer mudança. O teste da recusa verifica também que a fila permanece intacta e nenhum evento foi emitido. Com outro anfitrião ativo, a saída é permitida.
- **Número de lugares.** A lotação podia diminuir com um número negativo de convidados ou sofrer estouro na soma. Na referência, adotei zero como proibição de convidados, conforme o caso de encontro sem acompanhantes descrito no domínio. Os cenários que trazem três convidados declaram esse limite. A soma da ocupação usa um inteiro mais largo antes da comparação. Na criação, cada anfitrião ativo distinto ocupa um lugar. Oito provas de presença, papéis e convidados falharam na referência antiga.
- **Aviso ao criador.** Um nome de 255 letras cabe no grupo. Com o sufixo do assunto, ultrapassa os 255 caracteres da coluna antiga. A prova entre módulos observou o grupo criado e zero avisos em vez de um. A nova migração `0009` amplia o campo e a prova confere o assunto inteiro. Usei a caixa da bancada.
- **Grupo em preparação.** Na referência anterior, o mesmo pedido de detalhe recebeu 500 antes da aprovação e 200 depois. A nova consulta aceita a ausência, evita contar membros de um grupo inexistente e permite devolver 404. Mantive a paginação anunciada para países e tratei os casos de erro no cliente. A geração local alterou somente as rotas de países e detalhe de grupo no contrato utilizado pelo navegador.

## Segunda fase técnica

Três novos revisores voltaram aos fluxos corrigidos.

- Estendi o bloqueio por reunião às duas mudanças de papel. A prova segura a linha da reunião, espera que duas renúncias cheguem à disputa e só então libera a linha. Conferi também os caminhos de envio de desistência, nova inscrição e promoção.
- Os comandos de criação e edição usavam a data inicial duas vezes. Os testes comparam o período de nove dias e os horários exatos depois de mudar para 90 minutos. A migração `0010` retira da agenda as presenças encerradas, preservando as linhas históricas.
- Países e propostas validam os mesmos limites de página. O nome da proposta pode se repetir, então o identificador desempata a ordenação. O validador verifica o comprimento dos quatro campos antes de gravar. Os revisores descobriram uma chamada adiantada no próprio ensaio de API. Mudei a conferência para depois da abertura da sessão de estudo.

## Ensaios da referência

Na solução anterior, três provas de integração adicionais falharam. A duração observada era zero, a agenda ainda contava uma reunião depois da desistência e as duas operações de mudança de papel não chegaram ao bloqueio esperado antes do prazo da prova. No código corrigido, os **300 testes de 17 conjuntos** passaram em Release, com 139 de unidade, 118 de arquitetura e 43 de integração. O engano inicial na preparação de uma contraprova foi corrigido com a configuração de banco descartável do próprio roteiro. A comparação acima usa as execuções com as migrações aplicadas.

A bancada de HTTP usou rede de estudo, PostgreSQL 18.7 e serviços de teste. Exercitei a jornada de `./m api` até o grupo publicado. Vi a resposta 404 seguida de 200, as páginas de países, os pedidos de paginação inválidos e as recusas de proposta além dos quatro limites. O contrato e o cliente vieram do backend local. A prova com Chromium conferiu a geração, os tipos, o cadastro, a aprovação e a apresentação em tela estreita.

Repeti a inscrição e a entrega depois de reabrir a aceitação. O ensaio do navegador terminou com dois grupos publicados e verificou a reentrega nos dois destinos. No conjunto da referência passaram a simulação de falha durante o preparo local, o HTTPS, a cópia do PostgreSQL e a restauração em volume vazio. A referência exercitou o comando de reversão com a mesma tag. A troca entre versões diferentes foi verificada no Encontros, em outro laboratório.

## Primeira leitura independente

Três agentes começaram pelo Sumário da edição `7c1051d2034d` (prefixo da impressão SHA-256 das páginas concatenadas por nome). Cada um guardou a tentativa anterior ao primeiro anexo. Pelo texto, todos chegaram ao fim do capítulo 7. No 8, a implementação de persistência e a troca de mensagens dependem do primeiro pacote. Em uma cópia de cada tentativa, a **reprodução com anexos** continuou até a aula 26 com os 19 incrementos. Nenhum leitor recebeu a referência, as retomadas ou os relatos dos demais.

Cada tentativa congelada tinha 210 arquivos. Com a montagem de controle, coincidiram em conteúdo 207, 206 e 207 arquivos. Houve variações nos três projetos do SDK, nos marcadores de comentário do atalho de uma montagem e no modo de dois scripts chamados por Bash. Os estudantes provaram a recusa da segunda aprovação, retiraram a guarda em cópia, observaram a falha da prova e restauraram a regra. Esses ensaios são de agentes e não equivalem a um estudo com leitores humanos.

### O que a leitura mudou

- **Comandos.** Um `printf` depois de uma comparação falsa podia devolver sucesso. As conferências passaram a explicar a falha no próprio bloco. A experiência de desligamento do banco volta a iniciá-lo mesmo se o resultado divergir. A sequência distingue o relógio de estudo do relógio normal e diz quando abrir o editor e o arquivo da projeção.
- **Limite de cada prova.** Separei a montagem manual do decorator e a execução por HTTP. A recusa de uma duplicata, sozinha, não identifica a chave que causou o conflito. Acrescentei uma leitura dos IDs do pedido e da pauta, pois os cartões da interface mostram o nome e a situação.
- **Cliente.** Explicitei como incorporar uma mudança intencional depois de comparar o TypeScript, onde roda o exportador do contrato e como localizar a porta do painel. O exercício distingue o endereço interno do contêiner daquele usado pelo navegador.
- **Operação.** Dividi os blocos nos pontos em que é preciso enviar as duas propostas, conferir a sessão ou inspecionar a reversão. Mostrei como encerrar separadamente os projetos de origem e destino conservando os volumes.

### Dois defeitos dos ensaios fornecidos nos anexos

Na aula 16, duas threads escreviam pedidos e liam respostas pelo mesmo canal. O Bash terminava um processo para só então iniciar o outro. Fiz um único pedido iniciar dois comandos independentes. Durante a prova, uma sessão segura a projeção até haver um bloqueio concedido e outro em espera na tabela de eventos. A passagem do capítulo 15 ao 16 manteve o mesmo banco, os eventos anteriores e as cobranças paga e pendente. A recusa simulada de reinserção preservou a consulta. O teste observou a espera em PostgreSQL, recuperou cinco cobranças e conferiu que os fatos não mudaram. Uma execução adicional do migrador manteve as dez migrações.

Na aula 26, a primeira execução chegou à reversão e às duas recusas de restauração sobre banco ocupado. O migrador falhou na conexão depois do restore. O primeiro início do PostgreSQL de destino usava uma configuração provisória, diferente daquela que o script preparava depois. Passei a criar a configuração de cada projeto antes do primeiro uso. Comparei também IDs e estados, além do texto dos cartões. No novo ensaio, os cinco testes de Chromium passaram. A v2 e o retorno à v1 conservaram a sessão e os dois pedidos. O banco restaurado exigiu novo login e mostrou apenas o pedido anterior à cópia.

## Verificação da montagem

As três cópias congeladas da primeira turma compilaram em Release. Cada uma passou nos 50 testes de domínio, infraestrutura e arquitetura independentes do PostgreSQL. Na bancada de controle, a validação cumulativa percorreu as 26 etapas. As etapas 22 e 26 passaram em 60 casos cada, incluindo dez com PostgreSQL. Orval, build e tipos foram conferidos nas mudanças do cliente dos capítulos 19, 20, 21, 23 e 26. O roteiro final do cliente passou nos três testes de Chromium.

Após as correções, repeti a extração das 26 etapas e comparei os arquivos. Só quatro scripts diferiram. Os dois da projeção e o de restauração foram exercitados nas bancadas descritas acima. A quarta diferença é a orientação mostrada no fim do ensaio de observabilidade. Testei também o painel provisionado com Collector, Tempo, Prometheus e Grafana. Vi os dois rastros associados à proposta e os três contadores, com uma transição de envio, uma de aprovação e uma de publicação.

No Bash, passei à conferência do capítulo 9 um histórico sintético com uma linha em vez de duas. O bloco antigo imprimia a linha e terminava com sucesso. O novo interrompe a conferência com status 1 e aceita o histórico de duas linhas. Conferi a sintaxe dos blocos de terminal, incluindo os casos parciais do atalho dentro de um `case`.

## Segunda leitura independente

Três outros agentes partiram da edição `02de611e81a1`. Os três preservaram a tentativa por texto até a aula 7 e o limite de reprodução na aula 8. Cada montagem cumulativa chegou aos 210 arquivos. Coincidiram 206, 206 e 207 conteúdos com o controle. As diferenças recaíram outra vez em arquivos do SDK e comentários do atalho. Os três demonstraram a falha da regra de aprovação em cópia e sua recuperação. Em cada solução completa, compilação Release e 50 casos sem banco passaram.

- Duas leituras apontaram o mesmo falso negativo nos rastros. Com a conversão padrão para JSON, o nome acentuado do grupo podia estar presente e escapar da comparação. Injetei um nome fictício num rastro em memória. A verificação antiga aceitou a presença do nome. A atual a recusou e continuou aceitando a ausência. Repeti a jornada completa no painel com os dois rastros e os três contadores.
- No exercício do Watch, distingui os prazos de sincronização, cabeçalho, atualização da API e início do Chromium. A orientação de edição agora explicita a substituição da declaração completa. A observação do painel usa o ambiente que continua ligado, com seus próprios identificadores.
- Delimitei a prova de renovação ao resultado dos dois pedidos. A barreira coordena os clientes. A espera dentro do PostgreSQL é uma observação separada. Explicitei também a prioridade de uma entrada de fila que já existe e o instante em que o recebimento já ocorreu, mas a confirmação do transporte ainda está pendente.
- No contrato HTTP, distingui a falta de proteção no cadastro da validação de uma proposta já autenticada. Indiquei onde o servidor lê o identificador. A conferência de workflow usa o anexo da própria aula. O analisador local aceitou o arquivo, recusou a referência proposital a um job inexistente e aceitou o arquivo restaurado. A primeira tentativa de análise esbarrou na permissão de leitura do diretório temporário. Repeti a prova com acesso de leitura à cópia do exemplo.

## Releitura e alcance

Na primeira reaplicação em cópia, sobrepor apenas as aulas 21 e 25 ao fim do livro também substituiu arquivos que haviam evoluído depois. Registrei no Sumário a necessidade de reaplicar os incrementos na ordem das aulas, em pasta separada. Cada agente repetiu de 21 a 26 e preservou a montagem original. Só os dois scripts revistos de Watch e observabilidade mudaram de conteúdo nas três cópias. Depois de nova leitura das aulas 18, 24, 25 e do Sumário, indiquei o papel dos dois últimos comandos de retomada e como restaurar a API original depois de uma experiência com OpenAPI. Os blocos permaneceram iguais nessa última precisão.

A sequência de 14 a 16 preservou o banco e o histórico. No 15 verifiquei ainda o encontro sem inscrições e a agenda com horários e títulos. No 16 comparei cada cobrança com o grupo, o titular, a situação e a versão previstos pelo histórico. As contraprovas identificaram a troca de título e a inversão das colunas de titular e grupo. No laboratório do 21, o header mudou no mesmo contêiner e o Chromium recebeu o novo título na mesma aba, inclusive na repetição com os diagnósticos revistos. Conferi isoladamente as quatro mensagens de espera com uma condição falsa e uma tentativa por etapa.

A última montagem alterou cinco scripts em relação ao primeiro controle. Todos foram conferidos nos laboratórios específicos acima. Validei os 46 recursos, os 19 anexos incrementais, os blocos das páginas e as retomadas 7, 14 e 20 com 46, 114 e 176 arquivos. As duas primeiras retomadas mantêm os pacotes originais. A terceira incorporou o exercício corrigido de reconstrução.

Os resultados são locais. Adaptei a identificação dos ambientes, as sub-redes e as portas às bancadas isoladas. As repetições usaram os estados e as provas afetados, sem repetir toda a instalação em cada leitura. Não houve execução no Actions, publicação de livros ou operação na Railway.
