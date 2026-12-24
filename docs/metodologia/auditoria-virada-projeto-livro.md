# (18/34) Virada · Publicação, CI/CD e infraestrutura de APIs .NET

Revisão local em português da base `cba40d1`. Conferi o [projeto de referência](../../books/csharp/virada/project/README.md) antes da montagem pelos [15 capítulos](../../books/csharp/virada/pt-br/Sumário.md). As provas usaram o Docker local, o PostgreSQL descartável e o registro temporário de imagens em loopback. Na cópia de ensaio, escolhi uma faixa livre para a rede da CI. Nenhuma imagem foi enviada a um serviço externo.

## Primeira fase técnica

As três revisões independentes chegaram ao mesmo problema por caminhos distintos. Durante o canário, o grupo de controle já recebe azul. Uma consulta sem grupo confirmava o suposto retorno à azul mesmo quando o piloto permanecia na verde. O erro também afetava o caminho de recuperação do coordenador.

- **Contraprova.** Na cópia do laboratório, ativei o canário e confirmei a separação dos grupos. Retirei só a ordem de recarga das duas versões do script de troca, mantendo a verificação externa. O roteiro anterior declarou `ativo=azul` e saiu com zero. O novo exigiu que as duas conexões indicassem azul e devolveu 21. Depois da recarga real, confirmou o recuo. A versão indisponível foi recusada com 20 antes de receber tráfego.
- **Correção.** O comando de troca abre conexões novas para controle e piloto. Cada tentativa exige sucesso do cliente e confirmação das duas cores. O coordenador aplica a mesma regra ao verificar a separação dos grupos. Uma tentativa que não conseguiu ler a resposta não pode confirmar a cor.
- **Prova da limpeza.** Simulei uma falha com retorno 37 e saída vazia em cada uma das quatro consultas ao Docker. O ensaio anterior aceitou todas como ausência de recursos. Com as atribuições separadas, cada erro voltou com 37. Uma rede remanescente gerou 1 e uma limpeza sem sobras gerou zero. O registro também confere a leitura dos dois identificadores antes de compará-los.
- **Integração local.** Rodei `bash scripts/ensaio.sh`. Tanto `bash ci` quanto `./m ci` recusaram a versão divergente com 13 e aprovaram a versão correta com zero e uma única reserva. Foram quatro verificações de limpeza com Docker real.

## Segunda fase técnica

A revisão de contrato conferiu disputa pelo horário, repetição em fusos diferentes e recusa de alteração. A revisão de execução confirmou os controles de imagem e limpeza. A de operação identificou uma dependência da máscara de criação de arquivos do usuário.

Com `umask 077`, o processo sem privilégios da imagem .NET não conseguiu ler o arquivo de decisão de um operador com outro UID. A leitura isolada devolveu 1. A mesma leitura passou depois de tornar legível o arquivo temporário que contém somente a cor. A permissão é ajustada antes da publicação por troca de nome. Os relatórios ficam fora da subpasta montada. Corrigi também a posição dos parênteses no exercício do recuo e o revisor confirmou a linha após `bash -n`.

No primeiro plantão de referência, a interrupção em um segundo produziu 502 e o código 24. A drenagem com prazo de 25 segundos preservou a resposta 201. O recuo fechou com 68 reservas e 32 recusas. A promoção registrou 90 reservas e nenhuma recusa. A comparação SQL encontrou uma linha por pedido aceito e nenhum recibo faltante. Os totais variam com o tempo da troca.

O segundo plantão, com as permissões corrigidas e máscara `077` nas duas decisões, repetiu os resultados de interrupção e drenagem. Um piloto com dez erros e controle limpo devolveu 23, com 59 reservas e 29 recusas. A etapa sem falha promoveu a verde com 82 reservas. As duas conferências SQL fecharam com zero ausências. As provas de recibos retirados e repetidos devolveram 27.

## Do projeto às aulas

A aula 9 agora confere as consultas que identificam a imagem. A aula 12 explica por que a resposta de um único grupo pode esconder um recuo incompleto. A aula 15 confere a separação e o sinal de término da carga. A transcrição local aplicou 41 trocas únicas e conservou o fim do arquivo de dependências. A validação editorial executou os 15 estados e comparou os 30 arquivos finais com a referência. Conferi também 69 blocos de terminal e 31 destinos locais.

No ensaio de compatibilidade, montei imagens a partir dos programas efetivamente ensinados nas aulas 7 e 11. Cada versão abriu uma reserva com 201. A outra reconheceu o mesmo pedido com 200 e recusou a troca do cliente com 409. Inverti a ordem de quem gravava primeiro. O PostgreSQL confirmou duas reservas ao todo, uma de cada origem. Os plantões acima exercitaram a troca de tráfego com a mesma base de código em modos distintos.

## Primeira leitura independente

Três agentes partiram do sumário e dos textos em português (`4c74c594e8be`). Preservei as três tentativas antes da comparação. Cada uma reproduziu os 30 arquivos, inclusive a permissão do atalho.

- A1 reproduziu o código 2 ao pedir a virada com o atalho da aula 14. A prova da máscara aparecia antes de a aula 15 criar o comando.
- A2 confirmou a ordem e, em um exercício isolado, obteve 22 com controle afetado, 23 com falha só no piloto e zero com as duas amostras limpas. Observou que o encerramento do palco deixava aberto o banco de estudo retomado na aula 7.
- A3 confirmou a antecipação do comando e obteve 27 ao perder um par de pedidos ou trocar um identificador. A trilha íntegra chegou à consulta SQL no teste isolado.

Em cópias das três montagens, a coordenação restaurou dependências em modo travado, compilou em Release e verificou argumentos, disputa pelo horário, repetição e códigos da regra de decisão com banco temporário. Todas passaram.

A aula 7 encerra a bancada de estudo depois da recuperação. A aula 15 distingue o encerramento de cada ambiente e põe o exercício de máscara depois da rodada de referência. A nova transcrição produziu os mesmos arquivos em todas as etapas.

Conferi a separação com os dois bancos da aula 7. Depois de encerrar o palco, o serviço de estudo continuava em execução. Depois de `./m down`, já não restava contêiner da bancada e o volume de dados ainda existia. Na desmontagem do ensaio removi só os recursos temporários criados pela própria prova.

## Segunda leitura independente

Os três agentes seguintes montaram tudo pelo sumário da edição `029eb8194fbc`, antes de ver a comparação. O conteúdo dos 30 arquivos coincidiu em cada entrega. B2 acrescentou a permissão de execução a oito scripts lidos pelo interpretador. A aula exige essa permissão só para `m`. O ensaio em cópias dos originais passou com as três montagens, incluindo PostgreSQL, HTTP e decisão isolada.

B1, B2 e B3 testaram a falta de confirmação externa da verde. Na aula 14, `drenar` instalava o tratamento de saída somente depois de uma troca já capaz de mudar a rota. A falha 21 encerrava o roteiro com a verde selecionada. B3 identificou também uma comparação de identificadores vazios na aula 10.

## Retorno à revisão técnica

Antecipei o registro da tentativa de recuo à primeira troca. A rotina conserva o código original, avisa se não consegue confirmar a azul e só aguarda um cliente que chegou a iniciar. Na simulação sem rede, a mesma falha 21 deixou a verde antes e a azul depois. A falha adicional do próprio recuo gerou aviso e preservou 21. Os três revisores técnicos conferiram a lógica. Se a confirmação ultrapassar a janela de quarenta segundos, a contagem impede que se tome esse caso por uma drenagem válida.

No ensaio de integração, a primeira injeção de falha por entrada padrão retornou zero. Reproduzi o resultado com um comando que consome a entrada restante. Agora o ensaio lê a cópia do roteiro de um arquivo separado e fecha a entrada padrão. O controle isolado voltou a registrar 21.

O exercício de reaplicação usa um subshell com interrupção em erro, verifica a existência do primeiro identificador e exige o mesmo valor depois da aplicação. A comparação antiga aceitou duas leituras vazias. A nova devolveu 1 nesse cenário e com identificadores diferentes. Uma falha 17 da aplicação voltou como 17. O mesmo identificador não vazio passou com zero.

Na repetição com NGINX, a interrupção imediatamente depois de selecionar a verde devolveu 21 e os dois grupos voltaram à azul. O plantão terminou com 35 reservas e 19 recusas no recuo e 54 reservas na promoção. Nos dois casos o banco conferiu com os recibos. Repeti a montagem das 15 aulas com o validador, limitando a execução dos programas às aulas 14 e 15. Somente o arquivo `drenar` dessas etapas havia mudado.

## Terceira leitura independente

Três novos agentes encontraram 41 substituições únicas e montaram os mesmos 30 arquivos a partir das páginas `4eaaf3c15b51`. Após preservar as entregas, compilei e testei as três cópias com a bancada de banco e HTTP. Todas passaram. Os exercícios revelaram três pontos de atenção.

- C1 observou que, na versão manual da drenagem, o cliente poderia terminar com zero sem ter entrado na pausa. Confirmei com a porta na azul. O pedido recebeu 201, a repetição recebeu 200 e a verde mostrava zero ocupados. A montagem agora exige sucesso da troca e contador igual a um antes e depois da retirada da verde. Uma falha encerra a prova e tenta o recuo.
- C2 observou que a configuração sem falha e a avariada têm as mesmas cores. Mantive deliberadamente a configuração anterior em vez de presumir uma demora específica do NGINX. A medição deu zero. Com uma passagem confirmada pela azul antes da troca, a ausência da nova configuração passou a produzir 22. Apliquei a avaria e obtive 23 com dez erros no piloto. A sequência orienta a distinguir configuração antiga de falha real.
- C3 pediu o caminho do código 27 ao pedido faltante. A aula final distingue recibos sem linha, linhas excedentes e dados divergentes para a mesma chave. Conferi o procedimento em uma cópia dos 35 recibos aceitos. Retirei uma chave e troquei o canal de outra na lista simulada. A comparação isolou as duas alterações sem escrever no banco.

Depois de retirar a falha simulada, a amostra respondeu com dois grupos sem erros e código zero. O bloco manual da aula 14 executado no palco confirmou `ocupados=1`, preservou a resposta 201 e terminou com zero. Na releitura das três aulas, C3 também identificou uma ausência em recibos fictícios sem contar a recusa 503. Os três agentes confirmaram as correções sem outra pendência relevante.

A conferência final (`70f3cb04c241`) encontrou 70 blocos de terminal no texto e no manual, 31 destinos locais e os mesmos 30 arquivos nas três releituras. A revisão das instruções manuais preservou o programa de cada uma das 15 etapas.

As tentativas usaram agentes e transcrição assistida por scripts. A figura da aula 15 ficou fora das entradas de texto. Conferi a referência local e a regra da contagem por execução. As provas de falhas de recarga controlam a sequência de operações e não estimam a frequência desses incidentes. Não houve leitura-piloto humana, envio ao GitHub ou implantação externa.
