# 20. Teste as fronteiras, o banco e a compra no navegador

## Mapa do capítulo

- Escolher a menor fronteira capaz de provar o comportamento que importa.
- Verificar as dependências da Clean Architecture nos assemblies compilados.
- Aplicar as migrations em PostgreSQL real com Compose e chamar a API com `WebApplicationFactory`.
- Controlar falhas de SMTP, leases e expiração sem depender da varredura real em cada teste de integração.
- Percorrer cadastro, carrinho, checkout e recibo no Chromium com Playwright.

## Escolha a prova para cada pergunta

Um teste pode verificar que o checkout chama `Commit` no momento certo usando um armazenamento em memória. Isso ajuda a ler a regra, mas só o PostgreSQL consegue mostrar o que acontece quando duas transações tentam alterar a última unidade. O navegador responde a uma terceira pergunta. A cliente consegue confirmar a conta, escolher o produto, pagar e ver o resultado usando os formulários que entregamos?

| Pergunta | Ambiente | Evidência que vamos observar |
| --- | --- | --- |
| O caso de uso deixa de concluir quando uma linha falha? | xUnit e uma implementação controlada de `ICheckoutStore` | A sequência de reservas para na falha, a transação é descartada e `Commit` não é chamado. |
| A aplicação passou a depender de HTTP, de EF Core ou da API? | xUnit e referências dos assemblies | O teste acusa a dependência externa às camadas centrais. |
| O resumo ficou desatualizado antes da compra? | PostgreSQL e chamadas HTTP de teste | O nome, o preço, a quantidade ou o produto alterado volta no resumo e o estoque fica como estava até a confirmação. |
| Estado e outbox fazem rollback juntos? | `WebApplicationFactory`, EF Core e PostgreSQL real | Uma falha na inserção deixa o pedido pendente e sem mensagem. A próxima tentativa salva os dois. |
| Dois dispatchers podem enviar simultaneamente após uma falha? | PostgreSQL real e `IShopMailer` de teste | Um só adquire a mensagem. A tentativa repete o mesmo `Message-ID`. |
| A cliente consegue completar a compra? | Chromium, storefront, API, PostgreSQL e Mailpit | Cadastro confirmado, carrinho, pedido pago e recibo chegam pelos caminhos reais. |

Baixe o anexo e aplique depois do capítulo 19. O projeto de testes adiciona o suporte ao ASP.NET Core e o módulo PostgreSQL do Testcontainers. O teste de estoque do capítulo 3 e os testes de preço e transação dos capítulos 13 e 14 continuam na suíte. [Arquivos do capítulo 20](arquivos/eshop-capitulo-20.tar.gz)

```bash
archive="$HOME/Downloads/eshop-capitulo-20.tar.gz"
./m listar "$archive"
./m aplicar "$archive"
./m dotnet restore Shop.slnx --force-evaluate
./m dotnet restore Shop.slnx --locked-mode
```

## Entenda o isolamento do banco de teste

O Compose inicia um PostgreSQL 18.7 efêmero na rede privada. Cada instância de `StoreFixture` escolhe um banco com nome único no servidor `db`. As migrations criam a estrutura antes da primeira chamada. Assim, dois conjuntos de testes podem usar os mesmos identificadores sem dividir as compras. `WebApplicationFactory<Program>` inicia o ASP.NET Core no processo de teste. O `HttpClient` envia JSON e recebe cookies, inclusive para reproduzir a proteção antiforgery. Ao final, a fixture libera a aplicação e o Compose descarta o servidor e os dados. No executor com acesso direto ao Docker, sem `LAB_DB_KEY`, a mesma fixture usa Testcontainers para criar um servidor por instância. O trecho a seguir ilustra essa segunda opção. Na bancada do livro, mantenha o Compose e acompanhe o caminho que recebe `LAB_DB_KEY`. O executor usa a conexão de rede com o banco e dispensa acesso ao serviço do Docker. [Testes de integração no ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/test/integration-tests?view=aspnetcore-10.0) · [Testcontainers para .NET](https://dotnet.testcontainers.org/)

```csharp
await database.StartAsync();
// A factory recebe a string de conexão desse container.
await using var scope = app.Services.CreateAsyncScope();
await scope.ServiceProvider.GetRequiredService<ShopDb>().Database.MigrateAsync();
```

O ambiente `Testing` permite rodar o sandbox. Em `StoreFixture`, `Notifications:RunWorker` e `Reservations:RunWorker` desativam as passagens automáticas dos workers. Assim os cenários podem avançar a data da linha de teste, chamar a varredura diretamente e saber qual execução causou o resultado. As migrations são as mesmas do livro. As contas e produtos são preparados por teste, enquanto a base da vitrine no Compose fica disponível para os casos de navegador.

No teste de rollback da outbox, uma constraint temporária impede novas escritas em `order_notices` apenas no banco descartável. O checkout já criou a reserva. O `POST` de pagamento falha na gravação, e uma nova leitura confirma o estado `AwaitingPayment` sem linha de outbox para aquele pedido. Após retirar a constraint, a repetição conclui e persiste `Paid` com uma única mensagem. Esse teste cobre uma falha no commit. O teste do capítulo 19 cobriu uma falha posterior, na chamada ao SMTP.

Em `OrderNoticeTests`, um `RecordingMailer` simula o SMTP e conta tentativas com o mesmo `Message-ID`. O teste força uma falha, torna a mensagem elegível e chama dois dispatchers concorrentes, cada um com seu próprio escopo. Outro teste simula o lease vencido. Isso torna as provas sobre PostgreSQL previsíveis. O Mailpit da compra E2E continua verificando a integração real com o transporte SMTP.

### Faça a segunda tentativa terminar primeiro

Em `LateSmtpFailureAfterAnotherWorkerDeliveredIsNotARetry`, deixe A parado no envio. Marque sua autorização como vencida no banco e peça a B que trabalhe. Antes de soltar A, confira `SentAt`. Agora faça A voltar com uma falha. Procure zero falhas gravadas, a data preservada, uma única indicação de `lease_lost` no registro de A e nenhuma mensagem disponível para nova tentativa.

Em `BrokenReturnDoesNotStopTheNextExpiredOrder`, a falha é de outro tipo. Cem pedidos mais antigos reservam uma unidade cada do produto A. O pedido 101 reserva uma do produto B. No banco descartável, uma restrição impede apenas a reposição de A, identificado pelo preço de 9,87. O preço é uma marca do ensaio e nunca deve decidir a reposição na loja.

## Exercícios

### 1. Observe a diferença entre unitário e integração

Volte ao carrinho com dois produtos do capítulo 14. Um teste com um substituto do banco consegue observar que `Commit` não foi chamado quando a segunda reserva falhou. Agora imagine que alguém execute a primeira baixa em outra conexão, fora da transação. O substituto continuaria vendo a mesma sequência de chamadas. O primeiro produto, porém, teria perdido uma unidade. Para detectar o defeito, consulte o saldo por outra conexão depois que a tentativa terminar. No ensaio de duas linhas, o primeiro produto precisa continuar disponível e o carrinho deve manter ambas as linhas.

```bash
(
  set -euo pipefail
  export COMPOSE_PROJECT_NAME="loja-provas-$$-$RANDOM" COMPOSE_DISABLE_ENV_FILE=1
  LAB_DB_KEY=$(docker run --rm --network none mcr.microsoft.com/dotnet/sdk:10.0.405 cat /proc/sys/kernel/random/uuid)
  export LAB_DB_KEY
  lab() { docker compose -f compose.provas.yaml "$@"; }
  trap 'lab down --volumes' EXIT
  lab up -d --wait db
  lab run --rm --no-deps tests --configuration Release
)
```

O nome único separa este ensaio da loja aberta no navegador. A chave aleatória dura só o ensaio. `--wait` espera o banco ficar saudável. `--no-deps` roda apenas o executor indicado, que trabalha sobre uma cópia da solução. Os parênteses abrem um processo filho. Se você escolheu outro nome ao retomar a loja, o terminal continua com esse nome ao sair do bloco. Antes de iniciar o banco, registramos o encerramento com `trap`. Ele ainda conhece o nome do ensaio quando um teste falha. Confira o mesmo cuidado em `scripts/test-integration.sh`.

Para repetir, use o atalho a seguir. Primeiro rode o subconjunto sem banco. Depois compare com a execução completa.

```bash
bash scripts/test-integration.sh --unit --configuration Release
bash scripts/test-integration.sh --configuration Release
```

O primeiro comando executa os testes de domínio, aplicação e arquitetura. O segundo executa a solução toda, incluindo o PostgreSQL descartável. O Docker fica sob controle do terminal da máquina. A aplicação em teste só precisa falar com o servidor na rede privada.

Compare os totais do modo unitário e da suíte completa. No arquivo de testes do caso de uso, localize o cenário de reserva recusada e veja o que o teste de integração acrescenta. Abra `ExpiredReservationRejectsPaymentAndReturnsStockExactlyOnce`. Ele recusa o pagamento vencido antes de rodar a limpeza e dispara a limpeza duas vezes em paralelo. Assim a prova separa a regra do prazo da garantia de devolver a unidade uma vez.

Volte a `BrokenReturnDoesNotStopTheNextExpiredOrder`. Após a primeira passagem, o primeiro pedido de A continua pendente e não há unidades livres de A. O pedido de B já está cancelado e a unidade está disponível. Se o worker só lesse a primeira página, qual pedido ficaria preso? Retire a restrição e rode mais duas passagens. Confira o cancelamento e os saldos finais de cem unidades de A e uma de B. A repetição preserva esses saldos.

### 2. Confira a direção das dependências

Abra `tests/Shop.Tests/ArchitectureTests.cs`. `Assembly.GetReferencedAssemblies()` mostra as referências que a compilação usou. `Shop.Domain` fica só com o runtime, e `Shop.Application` pode referenciar `Shop.Domain` além do runtime. O teste separa assemblies de rede, como `System.Net.Http`, para detectar um `HttpClient` usado no núcleo. Ele também confere que `PlaceOrder` e `OrderLifecycle` pertencem ao mesmo assembly de aplicação. Se algum dia um caso de uso precisar consultar outro serviço, defina a operação na aplicação e implemente a chamada HTTP na parte externa.

```bash
./m dotnet test Shop.slnx --no-restore --configuration Release --filter FullyQualifiedName~ArchitectureTests
```

Os dois testes devem passar. Abra `CheckoutStore.cs` e `OrderStore.cs` em `Shop.Api/Persistence` e identifique onde a dependência do EF Core entra.

### 3. Confirme a compra pelo navegador e encontre o recibo

```bash
./m refresh
docker compose -f compose.yaml -f compose.browser.yaml run --rm --no-deps browser \
  node node_modules/@playwright/test/cli.js test chapter20.spec.ts
```

O Chromium confirma a conta com o link recebido, entra, adiciona a caneca, preenche o endereço e registra o pagamento simulado. O detalhe precisa mostrar **Pago**. A suíte aguarda o Mailpit exibir o assunto correto para aquela conta e verifica que o corpo aponta para o mesmo pedido. Esse teste consome uma unidade da caneca no laboratório. Use um volume de demonstração com estoque suficiente quando repetir o exercício.

### 4. Escolha o teste para uma agenda

Uma nova tela de reservas às vezes apresenta a mensagem de sucesso, mas duas pessoas acabam com a mesma sala. Identifique o teste que deveria falhar primeiro. Um teste unitário pode comprovar que o caso de uso recusa uma indisponibilidade simulada. Um teste concorrente com o banco prova que duas requisições reais não gravam a reserva em duplicidade. O E2E confere que o cliente é avisado da recusa. Cada teste responde a uma pergunta diferente e ajuda a localizar a falha.

## Confira e guarde

Guarde os lockfiles e o código dos testes. A suíte agora verifica a regra, a transação e o caminho de uso. No próximo capítulo, vamos comparar formalmente a promessa publicada aos clientes HTTP quando uma rota ou um campo muda.

[Voltar ao capítulo 19](19%20-%20Entrega%20e%20recuperacao%20do%20email.md) · [Sumário](Sum%C3%A1rio.md) · [Próximo capítulo · Testes de contrato OpenAPI](21%20-%20Testes%20de%20contrato%20OpenAPI.md)
