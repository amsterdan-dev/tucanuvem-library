# 19. Entrega do recibo e recuperação após falha

## Mapa do capítulo

- Escolher e tomar posse de uma mensagem pendente entre possíveis workers concorrentes.
- Enviar o recibo depois de encerrar a transação que reservou a linha.
- Reagendar uma falha de SMTP e recuperar uma tentativa abandonada.
- Parar o Mailpit e observar a mesma API retomar o envio quando o serviço voltar.

## Dê a cada tentativa um dono temporário

Na aula anterior, a compra de Ana já aparecia como paga. No banco, uma linha ainda esperava o envio do recibo. Quem vai cuidar dessa linha enquanto a loja atende Bruno?

Vamos colocar uma tarefa em segundo plano no mesmo programa. Esse **worker** procura recibos pendentes. Se duas cópias da loja encontrarem a mesma linha, uma precisa ter a vez de enviar. Se ela parar no meio do trabalho, outra precisa poder continuar. Por isso a vez de enviar tem prazo. Vamos chamar essa autorização temporária de `lease`.

Baixe o anexo e aplique sobre o capítulo 18. O novo `ShopMailer` é o adaptador SMTP. Recebe destinatário, assunto, caminho e uma identidade opcional de mensagem. O endereço público da loja vem da configuração. O Mailpit continua recebendo os e-mails de conta e passa a receber também o recibo. A migration já existe. [Arquivos do capítulo 19](arquivos/eshop-capitulo-19.tar.gz)

```bash
archive="$HOME/Downloads/eshop-capitulo-19.tar.gz"
./m listar "$archive"
./m aplicar "$archive"
./m refresh
```

| Peça | Responsabilidade |
| --- | --- |
| `OrderNoticeWorker` | Abre um escopo a cada dois segundos e tenta despachar até 16 mensagens naquele ciclo. |
| `OrderNoticeDispatcher.Claim` | Escolhe uma linha pendente, registra o lease e encerra a transação. |
| `ShopMailer` | Monta o link e chama o SMTP com prazo de 15 segundos. |
| `DispatchOne` | Registra `SentAt` no sucesso ou reagenda a falha, condicionado ao lease que o worker adquiriu. |

`Claim` usa este SQL, com a hora atual passada como parâmetro pelo EF Core.

```sql
SELECT * FROM order_notices
WHERE "SentAt" IS NULL AND "AvailableAt" <= @now
  AND ("LeaseUntil" IS NULL OR "LeaseUntil" <= @now)
ORDER BY "AvailableAt", "OrderId"
LIMIT 1 FOR UPDATE SKIP LOCKED;
```

`FOR UPDATE` bloqueia a linha durante a atribuição e `SKIP LOCKED` faz outro worker pular a linha que já está sendo adquirida. Depois do commit, o lease no banco continua dizendo quem possui a tentativa, mesmo que o bloqueio já tenha sido liberado. O lease dura dois minutos. Se o processo cair antes de concluir, outro poderá adquirir a linha depois de `LeaseUntil`. Essa estratégia serve a filas em tabelas, nas quais pular temporariamente um trabalho ocupado permite processar outros. [SELECT e SKIP LOCKED no PostgreSQL](https://www.postgresql.org/docs/18/sql-select.html#SQL-FOR-UPDATE-SHARE)

## Escreva a saída de uma falha

Em `OrderNoticeDispatcher.DispatchOne`, pare no `catch`. Para a caixa de entrada de Ana, “o servidor recusou a conexão” e “o servidor recebeu a mensagem” são situações diferentes. Que informação você guardaria na primeira delas? Esboce a atualização antes de ler a solução.

**Pista opcional.** Uma consulta a cada dois segundos não precisa gerar uma tentativa a cada dois segundos. Também pode ter se passado tanto tempo que a vez de enviar já pertence a outro processo.

**Compare.** A consulta `leased` seleciona o pedido e a autorização desta tentativa. Sobre ela, escreva uma atualização que some um a `Failures`, agende `AvailableAt` e limpe `Lease` e `LeaseUntil`. Mantenha `SentAt` vazio. A primeira espera é de cinco segundos. Depois de uma nova falha, dez. O expoente para de crescer em sete. Se a autorização mudou, a atualização do processo antigo não deve alterar a linha do novo dono.

Imagine que A informou uma falha depois de B já ter enviado o recibo. Qual frase você espera ler no registro? Para escolher, conte as linhas que `ExecuteUpdateAsync` alterou. Uma linha confirma o agendamento. Zero linhas indicam que A perdeu a autorização, mesmo que o erro SMTP de A tenha sido real. Nesse caso o evento `lease_lost` evita anunciar uma tentativa que ninguém agendou.

## Exercícios

### 1. A loja perdeu o pagamento ou o recibo?

Antes de executar, desenhe quatro colunas. Anote o estado do pedido, a contagem de falhas, se há envio registrado e se a autorização está livre. Preencha uma linha para o servidor de e-mail parado e outra para depois da recuperação. Qual coluna permite afirmar que Ana ainda tem um pedido pago?

```bash
bash scripts/test-smtp-retry.sh
```

O roteiro cria a conta enquanto o Mailpit responde, identifica a compra, para o correio e paga o pedido. Em seguida religa o correio e procura o recibo da mesma compra. Compara também a identidade e o instante de início da API. Reiniciar o programa poderia esconder um problema na retomada automática.

**Como conferir.** Em `Paid|1|f|t`, o pedido está pago, houve uma falha, o envio continua pendente e a autorização foi liberada. Na segunda linha, procure `t` na terceira posição e o recibo correspondente no Mailpit. A contagem de falhas pode ultrapassar um. Quando a terceira posição muda, a primeira continua `Paid`.

**Provoque uma falha diferente.** Em uma cópia de estudo, acrescente `.SetProperty(x => x.SentAt, clock.GetUtcNow())` à atualização do `catch`. Reconstrua com `./m refresh` e repita o roteiro. Ele deve parar na espera por uma notificação pendente. Compare a terceira coluna com a sua previsão. Retire a linha, reconstrua e repita com um novo pedido. Corrigir o programa não entrega automaticamente a mensagem antiga que ele marcou por engano.

**Onde termina a prova?** O correio pode aceitar a mensagem e o processo parar antes de registrar o envio. Quando a autorização vencer, outra tentativa pode entregar um segundo recibo. O `Message-ID` deriva do mesmo pedido nas duas tentativas. Essa identidade ajuda a reconhecer a repetição. A eliminação de duplicatas ainda depende do destinatário.

### 2. Escolha o ponto de retomada em outro domínio

Imagine uma aplicação que avisa por webhook quando uma matrícula é confirmada. Se a conexão cair depois de o receptor aceitar o evento, qual identificador ele pode usar para ignorar uma repetição? Quais dados ficam no banco antes da chamada externa? Dê nomes separados à transição local e à entrega externa. Isso ajuda a documentar o que pode ser repetido sem transformar o mesmo evento em duas inscrições.

## Confira e guarde

O pagamento e o envio agora avançam em ritmos diferentes e podem ser acompanhados no banco. Preserve o ambiente para o E2E do próximo capítulo. Vamos comparar o que se aprende com um teste unitário, com o PostgreSQL descartável do Compose e com um navegador de verdade. A mesma preparação também admite Testcontainers quando o executor tem acesso direto ao Docker.

[Voltar ao capítulo 18](18%20-%20Pagamento%20e%20outbox.md) · [Sumário](Sum%C3%A1rio.md) · [Próximo capítulo · Integração e E2E](20%20-%20Integracao%20e%20E2E.md)
