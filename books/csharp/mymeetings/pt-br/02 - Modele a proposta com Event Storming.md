# 2. Modele a proposta com Event Storming

Rui e Lia enviaram propostas chamadas “Arquitetura no Recife”. Só uma chegou à moderação. A equipe recebeu uma pergunta simples. De quem é a proposta que está na fila?

## Mapa do capítulo

- Reconstruir a linha do tempo da proposta a partir dos fatos do negócio.
- Identificar os atores, os comandos, as regras e as políticas que ligam uma ação à seguinte.
- Distinguir a decisão em Administration da criação do grupo em Meetings.
- Acompanhar as duas travessias entre módulos no desenho de outbox e inbox.
- Conferir as fronteiras no PostgreSQL do capítulo 1 e testar uma leitura da linha do tempo.

## Lia vê a proposta. O grupo já pode aparecer?

Lia enviou a proposta do grupo de arquitetura no Recife. Ela volta ao site e encontra o pedido na área de propostas. Uma pessoa moderadora, por sua vez, precisa encontrá-lo na pauta e decidir se deve aprovar. Para alguém que está procurando um grupo, o que interessa é se ele já foi criado e pode ser encontrado no catálogo. As três pessoas fazem perguntas sobre a mesma ideia em momentos diferentes.

No [capítulo 1](01%20-%20Da%20proposta%20ao%20primeiro%20ambiente.md), criamos a API e os primeiros schemas no PostgreSQL. Neste capítulo, o exercício usa esse ambiente para conferir o que existe e simular a leitura dos fatos do quadro. O modelo de domínio da proposta será implementado quando chegarmos aos agregados.

## 1. Comece pelos fatos

Event Storming é uma conversa de modelagem em torno de uma linha do tempo. Imagine Lia, uma pessoa da moderação e alguém da equipe de desenvolvimento diante do mesmo quadro. A primeira tarefa é colocar em ordem o que aconteceu. Deixe requisitos sem resposta ao lado da linha do tempo para poder discuti-los sem inventar uma regra. [Event Storming](https://www.eventstorming.com/) · [O quadro da proposta no projeto original](https://github.com/kgrzybek/modular-monolith-with-ddd/blob/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/README.md#23-event-storming)

![Quadro original. A faixa superior é Meetings. Na faixa inferior, Administration abre a avaliação e decide entre aprovar e rejeitar. Uma seta leva a aprovação de volta a Meetings.](imagens/proposta-de-grupo.jpg)

*Figura 1. Quadro da proposta de grupo. Kamil Grzybek, licença MIT.*

Leia os cartões laranja no passado. A proposta foi registrada em Meetings. A avaliação foi solicitada em Administration. A proposta foi aprovada ou rejeitada ali. No caminho da aprovação, Meetings aplicou a decisão quando recebeu a notícia. A criação do grupo vem a seguir no código de referência. É um passo próprio, que acrescentamos à nossa linha do tempo para poder verificar a aparição no catálogo. [Criação do grupo no projeto original](https://github.com/kgrzybek/modular-monolith-with-ddd/tree/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/src/Modules/Meetings/Application/MeetingGroups/CreateNewMeetingGroup)

Agora volte aos cartões azuis. Cada um contém uma ação que alguém ou alguma parte do sistema quer executar. **Propor grupo** é um comando. **Proposta registrada** é um evento. Se o comando for recusado, o fato correspondente deixa de existir nessa tentativa. No desenho, os cartões amarelos apontam para o objeto que carrega regras da proposta. Vamos estudar como ele vira um agregado quando começarmos a implementá-lo.

## Dois nomes iguais no mesmo quadro

Escreva três cartões em ordem. “Lia fez o pedido 31”, “Rui fez o pedido 32” e “a moderação recebeu o pedido 32”. Vire os dois primeiros, deixando apenas o nome do grupo à vista. Você ainda consegue ligar a entrega à pessoa certa?

Devolva a cada cartão o número do pedido. Esse número representa o identificador da proposta. Agora você consegue reconstituir duas histórias. Rui tem um recebimento pela moderação. Para Lia, só sabemos que o pedido foi registrado. A falta do terceiro cartão de Lia ainda não permite dizer se houve atraso ou perda.

No quadro original existe um caminho para rejeitar. Deixe-o desenhado como uma possibilidade de negócio. Nesta sequência vamos implementar a aprovação. Para afirmar que a rejeição também funciona, seria preciso encontrar uma entrada para a decisão e provar o efeito dela no pedido de Lia. O desenho sozinho não faz isso.

## 2. Encontre quem pede a ação e quem decide

| Quem inicia | Comando | Quem executa | Fato depois do sucesso |
| --- | --- | --- | --- |
| Lia, membro autenticado | Propor grupo | Meetings | Proposta registrada |
| Política que reage à proposta registrada | Solicitar avaliação | Administration | Avaliação aberta |
| Pessoa com permissão para moderar | Aprovar proposta | Administration | Proposta aprovada em Administration |
| Pessoa com permissão para moderar | Rejeitar proposta com motivo | Administration | Proposta rejeitada em Administration |
| Política que recebe a notícia da aprovação | Aplicar aprovação | Meetings | Aprovação aplicada em Meetings |
| Política que reage à aprovação aplicada | Criar grupo | Meetings | Grupo criado |

Uma **política** é o vínculo entre um fato e uma nova ação. Uma forma de escrevê-la é **quando a aprovação for recebida, peça a Meetings que aplique a aprovação**. A política também pode provocar um comando dentro do próprio módulo. Depois que a aprovação é aplicada, Meetings pode agendar a criação do grupo. A conversa sobre a política explica por que aparecem ações sem uma pessoa clicando naquele momento. [Comandos internos no projeto original](https://github.com/kgrzybek/modular-monolith-with-ddd/blob/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/README.md#38-internal-processing)

A **regra** limita quando uma ação pode ter sucesso. Administration exige uma avaliação ainda por decidir. Também exige um motivo ao rejeitar. A mesma avaliação tem uma decisão final, então uma segunda tentativa de aprovar ou rejeitar precisa respeitar o estado que já foi gravado. A permissão responde quem pode tentar. A regra de negócio responde em qual estado a tentativa é válida. [Regras da proposta em Administration](https://github.com/kgrzybek/modular-monolith-with-ddd/blob/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/src/Modules/Administration/Domain/MeetingGroupProposals/MeetingGroupProposal.cs)

O catálogo responde a uma consulta. Ele exibe o grupo que Meetings criou. Entre a aprovação e a criação, Administration já tem a decisão, e Meetings ainda pode estar esperando a mensagem ou executando o comando seguinte. Esse intervalo faz parte do desenho. É um exemplo de **consistência eventual**, em que cada módulo atualiza a própria parte em uma transação e os efeitos entre módulos aparecem depois.

Coloque também uma pergunta em aberto no quadro. Como Lia saberá que a proposta foi rejeitada? O quadro mostra a rejeição em Administration. O caminho que desenhamos para devolver a decisão a Meetings parte da aprovação. Para comunicar uma rejeição na interface do membro, precisamos definir onde a informação será mostrada e como chegará até lá. Dar nome à pergunta agora evita tratar um comportamento em discussão como uma funcionalidade pronta.

## 3. Atravessar uma fronteira significa publicar um contrato

A proposta tem um identificador que acompanha o fluxo. Em Meetings, ele aponta para a proposta original e sua evolução até a criação do grupo. Em Administration, identifica a avaliação e a sua decisão. Os módulos podem usar o mesmo identificador e manter registros próprios. O schema `meetings` abriga os dados de Meetings, e o schema `administration` abriga os dados de Administração. Essa divisão ajuda a localizar o dono da escrita. Os contratos e as dependências entre módulos precisam reforçá-la. [ADR da comunicação por eventos](https://github.com/kgrzybek/modular-monolith-with-ddd/blob/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/docs/architecture-decision-log/0014-event-driven-communication-between-modules.md)

![Diagrama original da integração. Na ida, a outbox de Meetings passa pelo barramento até a inbox de Administration. Na volta, a outbox de Administration envia a aprovação para a inbox de Meetings.](imagens/outbox-inbox.jpg)

*Figura 2. Integração entre Meetings e Administration com outbox, barramento e inbox. Kamil Grzybek, licença MIT.*

Um **evento de domínio** expressa um fato que interessa ao modelo do módulo. Um **evento de integração** é o contrato publicado para outro módulo reagir a esse fato. Por exemplo, Administration publica que a proposta foi aprovada e inclui o ID pelo qual Meetings consegue localizá-la. Meetings recebe o evento e decide qual comando executar com os dados que possui. O código de transmissão fica na infraestrutura. A decisão de aprovar continua no modelo de Administration. [Integração dos módulos no projeto original](https://github.com/kgrzybek/modular-monolith-with-ddd/blob/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/README.md#37-modules-integration)

Leia a figura de cima para baixo. Na ida, Meetings grava a proposta e registra sua mensagem de saída na mesma transação. Se a aplicação parar depois do commit, a **outbox** guarda a mensagem para uma tentativa posterior. A **inbox** registra a entrega em Administration. Na volta, o sentido se inverte. A aprovação é gravada em Administration, e a mensagem de saída leva a decisão até Meetings.

Se o trabalhador enviar a mesma mensagem novamente, sua identidade continua sendo a mesma. O ID da **mensagem** permite reconhecer a reentrega. O ID da **proposta** liga registros diferentes da mesma história. A proposta registrada e a aprovação são mensagens distintas, embora contem partes da história da mesma proposta. Mais adiante vamos testar a reentrega e verificar que ela deixa um único efeito de publicação.

## Exercícios

### Exercício 1 · Explique o intervalo entre as duas faixas

Redesenhe a figura 1 em duas linhas. Em cada linha, coloque um comando antes de um fato e marque quem inicia o comando. Depois responda a três perguntas.

1. Meetings gravou a proposta e o processo de entrega parou. Qual fato já aconteceu? O que falta em Administration?
2. A moderação aprovou a proposta, mas a mensagem de volta ainda aguarda processamento. O que a moderação pode confirmar? O que o catálogo pode informar?
3. A proposta, a avaliação e a aprovação carregam o mesmo ID de proposta. O que você usaria para identificar a reentrega de uma mensagem específica?

Confira o quadro com esta leitura. No primeiro intervalo, a proposta foi registrada e a avaliação ainda precisa ser aberta. No segundo, Administration já gravou a aprovação e o grupo ainda precisa ser criado em Meetings. No terceiro, o ID da mensagem distingue a reentrega da presença de outros fatos sobre a mesma proposta.

### Exercício 2 · Localize os módulos no ambiente do capítulo 1

Execute os comandos na pasta `mymeetings-livro`, usando os arquivos do capítulo 1. Se o ambiente foi encerrado, o Compose reutiliza o volume existente. A função abaixo executa `psql` no container, sem publicar o PostgreSQL na máquina.

```bash
export BASE_URL="http://127.0.0.1:${MYMEETINGS_HTTP_PORT:-5084}"

docker compose up -d --build
PRONTA="$(./m curl -fsS --retry 12 --retry-all-errors --retry-delay 1 \
  --max-time 5 "$BASE_URL/health/ready")"
(
  set -e
  trap 'echo "Confira o resultado e a etapa anterior." >&2' ERR
  test "$PRONTA" = Healthy
)

query_db() {
  docker compose exec -T postgres sh -ec '
    exec psql -X -v ON_ERROR_STOP=1 -U "$POSTGRES_USER" -d "$POSTGRES_DB" "$@"
  ' psql "$@"
}

FRONTEIRAS="$(query_db -Atc "
  SELECT string_agg(schema_name, ', ' ORDER BY schema_name)
  FROM information_schema.schemata
  WHERE schema_name IN ('meetings', 'administration');")"

printf '%s\n' "$FRONTEIRAS"
(
  set -e
  trap 'echo "Confira o resultado e a etapa anterior." >&2' ERR
  test "$FRONTEIRAS" = 'administration, meetings'
)
```

A resposta `Healthy` e os dois nomes demonstram que o host alcança um banco com os schemas preparados. Para provar quem tem o direito de alterar uma proposta ainda precisamos do código, dos contratos e dos testes de arquitetura. Guarde a função `query_db` no mesmo terminal para o exercício seguinte.

### Exercício 3 · Teste o que já aconteceu em cada ponto

Use dois casos fictícios. A proposta de Lia é aprovada e vira um grupo. A de Rui é rejeitada. A consulta trabalha com valores definidos no próprio exercício. A coluna `passo` indica a posição de um fato na história dessa proposta. Em cada fotografia, a consulta lê os fatos até o passo indicado e responde se houve abertura da avaliação, aprovação em Administration, aplicação em Meetings, criação do grupo ou rejeição.

```bash
RESULTADO="$(query_db -At <<'SQL'
WITH fatos(proposta, passo, modulo, fato) AS (
    VALUES
        ('lia', 1, 'meetings',       'proposta_registrada'),
        ('lia', 2, 'administration', 'avaliacao_aberta'),
        ('lia', 3, 'administration', 'proposta_aprovada'),
        ('lia', 4, 'meetings',       'proposta_aprovada'),
        ('lia', 5, 'meetings',       'grupo_criado'),
        ('rui', 1, 'meetings',       'proposta_registrada'),
        ('rui', 2, 'administration', 'avaliacao_aberta'),
        ('rui', 3, 'administration', 'proposta_rejeitada')
), fotografias(rotulo, proposta, ate) AS (
    VALUES
        ('1. após o envio',      'lia', 1),
        ('2. na pauta',          'lia', 2),
        ('3. decisão gravada',   'lia', 3),
        ('4. decisão aplicada',  'lia', 4),
        ('5. grupo criado',      'lia', 5),
        ('6. rejeição de Rui',   'rui', 3)
)
SELECT p.rotulo,
       bool_or(f.modulo = 'administration' AND f.fato = 'avaliacao_aberta'),
       bool_or(f.modulo = 'administration' AND f.fato = 'proposta_aprovada'),
       bool_or(f.modulo = 'meetings' AND f.fato = 'proposta_aprovada'),
       bool_or(f.modulo = 'meetings' AND f.fato = 'grupo_criado'),
       bool_or(f.modulo = 'administration' AND f.fato = 'proposta_rejeitada')
FROM fotografias AS p
JOIN fatos AS f ON f.proposta = p.proposta AND f.passo <= p.ate
GROUP BY p.rotulo
ORDER BY p.rotulo;
SQL
)"

ESPERADO="$(cat <<'TXT'
1. após o envio|f|f|f|f|f
2. na pauta|t|f|f|f|f
3. decisão gravada|t|t|f|f|f
4. decisão aplicada|t|t|t|f|f
5. grupo criado|t|t|t|t|f
6. rejeição de Rui|t|f|f|f|t
TXT
)"
printf 'Ponto|Avaliação foi aberta|Aprovada em Administration|Aplicada em Meetings|Grupo criado|Rejeitada\n%s\n' "$RESULTADO"
(
  set -e
  trap 'echo "Confira o resultado e a etapa anterior." >&2' ERR
  test "$RESULTADO" = "$ESPERADO"
)
```

A avaliação aparece na pauta antes da decisão. A coluna da aprovação fica verdadeira quando Administration grava sua decisão. A coluna do grupo só muda quando Meetings cria o grupo. A rejeição de Rui fica no caso de Rui, porque a junção usa a identidade da proposta. Experimente antecipar o passo de `grupo_criado` de `5` para `3` e rode o bloco outra vez. A coluna do grupo fica verdadeira cedo demais, e a última comparação falha. Restaure o passo original. As verificações do fluxo de ponta a ponta vão transformar essas expectativas em operações reais do aplicativo.

Ao terminar, use `docker compose down` para encerrar o ambiente. Leve uma pergunta para o [próximo capítulo](03%20-%20Desenhe%20as%20fronteiras%20do%20mon%C3%B3lito%20modular.md). Em qual ponto do desenho um módulo conseguiria acessar dados do outro, e que estrutura no código pode impedir isso?
