# 6. A tarefa que chegou duas vezes

A etiqueta de uma peça está na lista duas vezes. Bia só fez um pedido e tem certeza de que viu uma mensagem de tempo esgotado. Se a gravação demorou 20 ms e a resposta ficou presa por mais um segundo, quem está errado? Os dois fatos podem ser verdadeiros ao mesmo tempo.

## Separe interrupção de incerteza

![O banco confirma antes de o prazo do cliente acabar. A repetição com a mesma chave recupera o número sem duplicar o pedido.](imagens/desenho-06.png)

Se o servidor morreu antes de receber, não há transação. Se caiu após o commit, a confirmação pode ter se perdido. Entre esses pontos, o cliente não tem uma visão privilegiada da gravação. Um timeout limita a espera. Para estabelecer o estado precisamos de uma leitura ou de uma maneira de repetir a operação sem duplicar seu efeito.

Volte à bancada saudável, duas aplicações, db01 como primário, versão v1. Abra `ops/falha` e `ops/sondar`. O primeiro chama o segundo em paralelo e injeta a interrupção na API de app01. São 42 tentativas com cerca de 190 ms de descanso após cada resposta. A pausa acontece **depois** da leitura. Uma resposta lenta também atrasa a próxima amostra. Para manter a taxa de chegada independente compare com o k6 do capítulo 3.

```bash
# A, acompanhe em outra janela
export LAB=oficina
export D="$PWD/.estado/$LAB"
docker compose -p "travessa-$LAB" --env-file "$D/versoes" \
  -f compose.yaml logs -f --tail 10 lb01
```

O primeiro `-f` indica o arquivo Compose. O `-f` depois de `logs` acompanha o fluxo de log. Encerre essa leitura com Ctrl+C. Na primeira janela execute o ensaio uma vez.

```bash
(
  set -euo pipefail
  : "${LAB:?defina a bancada principal}"
  # A
  export D="$PWD/.estado/${LAB:?defina a bancada principal}"
  bash ops/falha
  head "$D/tempos"
  awk 'NF!=4 || $2!="200" || $4!="0"{print}' "$D/tempos"
  ./m lab estado
)
```

O roteiro usa `docker compose kill -s SIGKILL api01` dentro do projeto selecionado. Diferente de uma parada graciosa, o processo não termina o trabalho por vontade própria. Guarde o instante anterior ao comando, o primeiro DOWN observado, cada status e a última falha antes de uma sequência estável. Na saída de `ops/falha` anote `antes do corte` e `primeiro DOWN observado`. Os dois números usam a mesma unidade da primeira coluna de `tempos`. A diferença inclui o custo de interromper o serviço e consultar o controle. Situe as tentativas nesse intervalo antes de concluir quanto durou a falha percebida. A primeira coluna do arquivo é tempo de início em milissegundos desde a época Unix. A segunda traz o status HTTP, a terceira a duração em segundos e a quarta a saída de `curl`. Imagine que o cabeçalho traga 200 e o corpo fique pela metade. Se o prazo terminar, a quarta coluna pode marcar 28. A tentativa conta como falha. A sonda mede transporte e status. A carga do capítulo 3 também verifica o conteúdo. Para estimar o fim de uma tentativa some a terceira coluna multiplicada por mil à primeira.

Na primeira passagem editorial observamos a retirada em até 1.696 ms e três falhas em 42 tentativas. Em outra execução o limite observado foi 2.741 ms e houve quatro falhas. O cronômetro inclui o comando Docker e o intervalo de inspeção. Essas diferenças são compatíveis com a fase das sondas e com disputa de CPU. Não extrapole esses percentuais para um mês. O nó B atendia durante a falha e o retorno de A passou pela política `rise`. Se o ensaio interromper antes do fim, em A use `./m lab dc start api01` e aguarde as duas duplas em UP.

## De qual tentativa é esse recibo?

O telefone de Bia envia a chave `a`. Uma biblioteca do aplicativo acrescenta outra linha do mesmo cabeçalho com `b`. Se o servidor transformar a coleção inteira em texto, duas linhas podem virar `a,b`. E se outro cliente já tiver usado justamente `a,b`? O banco pode fazer tudo certo e guardar um recibo sob a identidade errada.

Decidimos que a chave da Travessa, quando presente, tem um único valor não vazio, sem vírgula, com até 80 unidades de `string.Length` em C#. Para os identificadores ASCII da bancada, cada caractere ocupa uma unidade. Essa é uma regra do nosso aplicativo. O [HTTP permite combinar determinadas linhas de cabeçalho](https://www.rfc-editor.org/rfc/rfc9110.html#section-5.2). Por isso, em `api/Tarefas.cs` conferimos a quantidade de valores antes de convertê-los em texto e também barramos a vírgula se um intermediário já tiver unido as linhas. A decisão acontece antes de abrir a conexão com o banco.

Veja a primeira parte de `ops/repetir`. O cliente apresenta duas linhas, uma linha combinada, um valor vazio e uma chave de 81 caracteres. No curl, `-H 'Idempotency-Key;'` envia um campo vazio. Com dois-pontos e sem valor, você poderia estar testando a **ausência** dele. O roteiro exige quatro respostas 400. Ele ainda aceita um pedido sem o cabeçalho para medir o custo de uma repetição sem proteção.

O que denuncia uma gravação indevida mesmo se a API responder 400? Em `ops/falha`, contamos os pedidos de Bia antes e logo depois das quatro recusas. Os números precisam coincidir. Só então completamos uma chave nova com zeros até chegar a 80 caracteres. Uma regra que recusasse 80 junto com 81 também reprovaria a bancada, pois essa chave precisa ganhar um recibo.

## Aplique o defeito depois do commit

A segunda parte do script usa `ops/repetir` no cliente. O cabeçalho didático `X-Atrasar-Recibo: sim` segura a resposta por 1,2 segundo **depois** da gravação. O cliente dá 650 ms. O código de saída 28 de curl é esperado nesse ponto. Uma recusa de conexão não satisfaz a prova. Não habilite esse mecanismo de atraso fora da oficina.

```bash
# A, após o ensaio
./m lab sql db01 -c "SELECT id,nome FROM patio.itens WHERE nome='Pedido de Bia' ORDER BY id"
./m lab sql db01 -c "SELECT id,nome FROM patio.recibos WHERE nome='Pedido de Bia'"
```

O primeiro par de tentativas sem chave gera dois itens. O segundo inclui o mesmo `Idempotency-Key` nos dois envios e acrescenta só um. O total cresce três, com um recibo durável. Reutilizar essa chave para outro conteúdo resulta em 409. O formulário que veio do Pátio continua fazendo POST sem chave. A proteção comprovada vale para o cliente que guarda e reapresenta a identidade do pedido.

Em `api/Tarefas.cs` seguimos uma única transação. A trava consultiva `pg_advisory_xact_lock` serializa quem apresenta o mesmo hash da chave. O SQL seguinte procura a **chave completa**. Uma colisão de hash pode atrasar pedidos independentes, mas não deve misturar recibos. Se já há registro, comparamos nome e categoria normalizados. Se não há, criamos item e recibo antes do commit. A chave primária do recibo fornece outra barreira. O descarte da transação libera a trava. Uma fila externa, cobrança ou disparo de e-mail exigiria ainda uma estratégia própria para o efeito fora do banco.

Ainda falta uma situação. O reenvio de Bia veio depois da confirmação. Ele também passaria se a primeira consulta dos dois pedidos pudesse acontecer ao mesmo tempo.

No fim de `ops/falha`, uma terceira conexão toma a trava de outra intenção, com o prefixo `Dupla-` no nome da peça. Um cliente envia o mesmo conteúdo diretamente a cada API. A conexão de guarda olha em `pg_locks` até encontrar **duas esperas pela mesma trava**. Se o prazo se esgotar antes, o teste falha. Com a liberação, uma resposta deve trazer 201 e a outra 200. Os dois IDs precisam levar à mesma peça, com um único recibo e uma linha para aquele nome. O terminal mostra `Duas esperas, um 201 e um 200 com o mesmo número.` O teste de Bia continua com seus três itens, e esta disputa acrescenta outra peça identificada pelo próprio nome.

A chave nasce no cliente antes da primeira tentativa e pertence a uma intenção, não a uma conexão. Num produto com várias contas, delimite-a por cliente e operação, defina retenção e não devolva um resultado privado a quem descubra uma chave. A oficina tem um único contexto sintético.

## Desligue a máquina, depois atrase só o enlace

No perfil padrão, deixe a aplicação acessível em H e rode a carga em R de lb01. Em duas outras janelas de H acompanhe as sondas e o estado do convidado. Faça o mesmo teste de leitura antes de qualquer falha. As próximas intervenções ficam separadas do teste de processo.

```bash
# H, somente a VM de aplicação descartável
virsh -c qemu:///system dominfo travessa-app01
virsh -c qemu:///system shutdown travessa-app01
virsh -c qemu:///system domstate travessa-app01
# Após observar o desligamento e o serviço em app02
virsh -c qemu:///system start travessa-app01
```

`shutdown` é uma solicitação ao sistema convidado. Registre quando parou de responder e quando o estado mudou. Como o Compose de estudo não inicia sozinho, em R da máquina recuperada rode `docker compose up -d api web`. Aqui desaparecem tanto Node quanto API. Em uma VM descartável com console e autorização para perder o estado volátil, uma interrupção abrupta tem outra semântica. A falha do primário será tratada à parte.

Para atraso use **o console do hipervisor**, dentro da VM app01, com apenas a interface da rede virtual isolada. Confira endereço e qdisc, a disciplina que organiza a fila de saída. Se já houver regra personalizada, preserve-a e use um convidado novo. Atrasar o tráfego dessa placa também pode atrasar SSH. Nunca rode o bloco no host.

```bash
# V, exclusivamente console de travessa-app01, placa isolada
ip -br address
tc qdisc show dev enp1s0
sudo tc qdisc add dev enp1s0 root netem delay 180ms 20ms
tc -s qdisc show dev enp1s0
# Depois de uma amostra, somente se o add anterior foi seu e teve sucesso
sudo tc qdisc del dev enp1s0 root
tc qdisc show dev enp1s0
```

NetEm introduz atraso e variação na saída. Uma leitura SSR pode atravessar a interface várias vezes, inclusive a caminho de db01. Não espere aumento de exatamente 180 ms no navegador. Compare uma leitura direta com o HTML e confira os contadores da fila. Se `add` falhar, não faça `del`. Após remover, compare com o estado inicial e repita a amostra.

## Decida se tenta outra vez

Para uma leitura com orçamento de 1,5 segundo, experimente no papel duas tentativas de até 500 ms e uma espera aleatória entre 50 e 150 ms. Reserve a diferença para propagação e retorno. *Backoff* aumenta a pausa conforme a sequência de falhas. *Jitter* sorteia parte dela para evitar que todos repitam juntos. Uma tentativa inicial mais duas repetições em cada uma de três camadas podem gerar 27 chamadas no fundo. Escolha uma camada responsável, limite pelo prazo total e não repita erros de validação. No balanceador fixamos `retries 0` para enxergar os efeitos.

Um *circuit breaker* reúne falhas de uma dependência. Ao abrir, recusa chamadas temporariamente e evita manter todas as conexões presas. Em meia abertura libera poucas sondas antes de restabelecer o fluxo. Ele não descobre se um POST anterior gravou. Para isso existe o recibo. Em `caderno/m` adicione `falha) exec bash ops/falha "$@" ;;` e atualize a ajuda.

## Quanto pesa um clique insistente?

O navegador decide tentar até três vezes, contando a primeira. A entrada faz o mesmo e cada execução da API chama um fornecedor com até três tentativas. No pior caso simplificado, são `3 × 3 × 3 = 27` chamadas ao fornecedor por uma intenção. Se cem pessoas clicarem ao mesmo tempo, o serviço que acabou de ficar lento pode receber até 2.700 chamadas. Esse é um cenário proposto para comparar políticas. Nossa configuração de HAProxy mantém `retries 0`.

Dê a uma camada a responsabilidade de tentar novamente. Ela precisa saber se ainda há tempo, se o erro é transitório e se repetir preserva a intenção. Varie o intervalo entre tentativas para evitar que cem clientes acordem juntos. Quando o prazo se esgotar, responda com a incerteza que realmente existe. “Ainda estamos conferindo o pedido” evita induzir a pessoa a cadastrar outra peça. Para sustentar a mensagem, ofereça uma consulta da operação pelo identificador autorizado.

Agora mude uma hipótese do laboratório. No meio da transação, antes do commit, alguém manda um e-mail. O banco falha e desfaz a tarefa. O e-mail não volta. Mesmo com recibos únicos, o próximo envio pode mandar outra mensagem. Uma saída é registrar a intenção de notificar na **mesma transação** da tarefa. Um processo separado entrega depois, com uma identidade estável e tratamento de repetição também no consumidor. O recibo local garante só o que entrou na sua transação. O custo de tentar de novo em vários níveis aparece nos [exemplos de falhas em cascata](https://sre.google/sre-book/addressing-cascading-failures/).

## Versões e fontes

PostgreSQL 18.7, HAProxy 3.2.29 e Linux com iproute2 nas VMs. Interrupção do processo e resposta perdida foram medidas. Desligamento de convidado e atraso de interface ficam para a rede privada do leitor. Consulta em 18/12/2026. [repetição e jitter](https://aws.amazon.com/builders-library/timeouts-retries-and-backoff-with-jitter/) · [NetEm](https://man7.org/linux/man-pages/man8/tc-netem.8.html) · [circuit breaker](https://learn.microsoft.com/en-us/azure/architecture/patterns/circuit-breaker) · [INSERT](https://www.postgresql.org/docs/18/sql-insert.html).

## Sua vez

O cliente recebeu 409 na terceira tentativa e alguém propôs gerar outra chave automaticamente. Investigue primeiro o registro e a carga enviada. Escreva quais fatos permitem repetir e quais exigem outra decisão da pessoa que fez o pedido.

### Depois da tentativa

Chave e conteúdo equivalentes permitem recuperar o recibo existente. Um 409 indica outra intenção ou um defeito do cliente. Criar nova chave sem investigar pode duplicar a peça. Preserve a evidência do que foi confirmado mesmo que a interface esteja indisponível.

[Baixar todos os arquivos do Travessa](arquivos/travessa.tar.gz) · [Voltar ao sumário](Sum%C3%A1rio.md)
