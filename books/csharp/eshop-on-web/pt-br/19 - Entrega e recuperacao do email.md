# 19. Entrega do recibo e recuperação após falha

## Mapa do capítulo

- Escolher e tomar posse de uma mensagem pendente entre possíveis workers concorrentes.
- Enviar o recibo depois de encerrar a transação que reservou a linha.
- Reagendar uma falha de SMTP e recuperar uma tentativa abandonada.
- Parar o Mailpit e observar a mesma API retomar o envio quando o serviço voltar.

## Dê a cada tentativa um dono temporário

Ana já enxerga o pedido pago quando o servidor de e-mail fica indisponível. O worker vai tentar entregar a mensagem que o capítulo 18 guardou. Se houver duas instâncias da API, os dois processos podem encontrar trabalho. Precisamos que cada tentativa pertença a um worker, e que a posse possa ser recuperada quando ele desaparecer.

Baixe o anexo e aplique sobre o capítulo 18. O novo `ShopMailer` é o adaptador SMTP. Recebe destinatário, assunto, caminho e uma identidade opcional de mensagem. O endereço público da loja vem da configuração. O Mailpit continua recebendo os e-mails de conta e passa a receber também o recibo. A migration já existe. [Arquivos do capítulo 19](arquivos/eshop-capitulo-19.tar.gz)

```bash
archive="$HOME/Downloads/eshop-capitulo-19.tar.gz"
tar -tzf "$archive"
tar -xmzf "$archive"
shop_refresh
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

## Reagende no banco e trate o intervalo incerto

O envio ocorre fora da transação que adquiriu a linha. Um SMTP lento não mantém o bloqueio aberto. Em caso de falha tratada, o código soma uma tentativa, limpa o lease e atrasa `AvailableAt` em 5, 10, 20 segundos e assim por diante, até o teto de 640 segundos. O `UPDATE` inclui o UUID do lease para que um worker que perdeu a posse não sobrescreva o estado de uma tentativa mais recente. O mesmo filtro protege a gravação de `SentAt`.

Há um intervalo que nosso banco não controla. O SMTP pode aceitar a mensagem e o processo cair antes de marcar `SentAt`. Depois de vencer o lease, a loja pode enviar de novo. A outbox preserva a intenção e permite reentrega. Ela não garante que um servidor SMTP aceite exatamente uma cópia. O `Message-ID` estável, derivado do pedido, ajuda a correlacionar tentativas e permite deduplicação quando o receptor oferece essa garantia. Para o usuário, `SentAt` registra que o aplicativo concluiu o envio ao SMTP, sem afirmar que o e-mail foi lido ou entregue na caixa final.

## Exercícios

### 1. Derrube o SMTP após preparar o pedido

```bash
bash scripts/test-smtp-retry.sh
```

O script usa o ambiente do livro, com conta fictícia e uma compra identificada só para o teste. Ele confirma a conta antes de parar o Mailpit, paga enquanto o SMTP está indisponível e espera o banco registrar a primeira falha. Depois inicia o Mailpit novamente e procura o recibo pela API da caixa de testes. Ele compara o ID e o horário de início do container da API antes e depois para provar que o mesmo processo de serviço retomou o trabalho. [API do Mailpit](https://mailpit.axllent.org/docs/api-v1/)

Leia as quatro colunas impressas. Elas representam estado do pedido, falhas, presença de `SentAt` e ausência de lease. Durante a indisponibilidade, o esperado é `Paid|1|f|t` ou um contador maior. Depois da recuperação, o resultado passa a `Paid|1|t|t`. O `Paid` aparece antes de existir recibo, e o e-mail final aponta para o mesmo pedido. O teste usa SMTP real do Mailpit. O capítulo 20 também vai testar uma falha controlada e a retomada de um lease vencido sem depender do relógio da varredura.

### 2. Escolha o ponto de retomada em outro domínio

Imagine uma aplicação que avisa por webhook quando uma matrícula é confirmada. Se a conexão cair depois de o receptor aceitar o evento, qual identificador ele pode usar para ignorar uma repetição? Quais dados ficam no banco antes da chamada externa? Dê nomes separados à transição local e à entrega externa. Isso ajuda a documentar o que pode ser repetido sem transformar o mesmo evento em duas inscrições.

## Confira e guarde

O pagamento e o envio agora avançam em ritmos diferentes e podem ser acompanhados no banco. Preserve o ambiente para o E2E do próximo capítulo. Vamos comparar o que se aprende com um teste unitário, com o PostgreSQL isolado do Testcontainers e com um navegador de verdade.

[Voltar ao capítulo 18](18%20-%20Pagamento%20e%20outbox.md) · [Sumário](Sum%C3%A1rio.md) · [Próximo capítulo · Integração e E2E](20%20-%20Integracao%20e%20E2E.md)
