# 13. Transações, concorrência e repetição

## Mapa do capítulo

- Identificar o ponto que decide qual retirada ganha.
- Distinguir consistência de escrita, repetição e perda de resposta.
- Conferir a fronteira modular sem depender do processo Web.

## A ordem em que as coisas acontecem

Dois balcões veem o mesmo exemplar disponível. Ambos enviam o `POST`. Cada requisição tem seu `DbContext`, e ambos podem encontrar o exemplar com `AnyAsync`. No instante da gravação, o índice único enxerga que as duas tentativas disputam a mesma chave. Se o primeiro INSERT for confirmado e continuar ativo, o outro termina com conflito. Ainda precisamos conferir a ordem dos horários antes de confirmar a primeira retirada.

A devolução é um segundo exemplo. Imagine que o banco já gravou `returned_at`, mas o cliente perdeu a resposta HTTP. Quando ele repete a mesma URL, o UPDATE afeta zero linhas e a API encontra o registro devolvido. O resultado é `204` novamente. Se outra retirada aconteceu nesse intervalo, ela tem outro identificador. A repetição da antiga devolução não afeta o empréstimo novo.

**Uma linha ativa e uma história sem sobreposição são a mesma coisa?** A instância B da API recebe uma retirada e lê 10h05 no próprio relógio. O cliente enviou apenas o código do leitor. B tenta inserir, mas a transação de A está encerrando o empréstimo anterior. Quando A confirma a devolução das 10h06, o índice libera a chave. Se B confirmasse a retirada das 10h05, haveria um minuto de sobreposição.

O índice único limita a quantidade de empréstimos ativos. A restrição de datas compara instantes em uma linha. Para comparar **duas** linhas, B consulta as devoluções depois de obter a chave, ainda dentro da transação. No isolamento padrão [Read Committed do PostgreSQL](https://www.postgresql.org/docs/18/transaction-iso.html#XACT-READ-COMMITTED), a consulta seguinte enxerga a devolução que A acabou de confirmar. B desfaz a própria inserção e a API responde `409`. Se a nova retirada começar exatamente às 10h06, a comparação `>` permite confirmar. Essa regra vale para as escritas que passam pelo adaptador do Circula. Um INSERT manual pode contornar a consulta.

Uma criação com POST tem outro contrato. Se a resposta de criação se perder, repetir a retirada recebe `409` enquanto o empréstimo original está ativo. Se ele for devolvido antes da repetição, o mesmo POST pode criar outro empréstimo. Por isso a exclusividade do empréstimo ativo e o reconhecimento de uma tentativa repetida são garantias distintas. Uma evolução possível é aceitar uma chave idempotente por cliente e operação, guardar a chave e a identidade ou hash da entrada na mesma transação da escrita, e recuperar o recibo na repetição compatível. Uma repetição com a mesma chave e entrada diferente deve ser sinalizada como conflito. O índice atual protege a regra do negócio mesmo enquanto uma política de retry é discutida.

## Observe a espera em dois terminais

Use um banco de laboratório, como o do capítulo 10, com a API parada. Crie uma tabela pequena compartilhada pelas duas sessões. Uma tabela temporária serviria para uma sessão só, então usamos um schema descartável. Só continue para as duas sessões se o bloco inteiro terminar com sucesso. Se o nome já existir, não rode as inserções nem a limpeza abaixo. Reserve um nome livre e use-o em todas as sessões e no encerramento deste exercício.

```bash
# Máquina
docker compose exec -T postgres psql -v ON_ERROR_STOP=1 -U circula -d circula <<'SQL'
BEGIN;
CREATE SCHEMA laboratorio_concorrencia;
CREATE TABLE laboratorio_concorrencia.retiradas (
    id integer PRIMARY KEY,
    exemplar integer NOT NULL,
    devolvido_em timestamptz
);
CREATE UNIQUE INDEX ix_laboratorio_retirada_ativa
    ON laboratorio_concorrencia.retiradas (exemplar) WHERE devolvido_em IS NULL;
COMMIT;
SQL
```

Abra dois terminais da máquina na pasta do Compose e rode o mesmo comando de conexão em ambos. Os blocos SQL seguintes são para colar **dentro do psql**, uma sessão de cada vez.

```bash
# Máquina
docker compose exec postgres psql -U circula -d circula
```

**Cenário 1, A confirma.** Na sessão A, inicie a transação e deixe-a aberta.

```sql
BEGIN;
INSERT INTO laboratorio_concorrencia.retiradas (id, exemplar) VALUES (1, 10);
```

Na sessão B, tente inserir outra retirada do exemplar 10.

```sql
BEGIN;
INSERT INTO laboratorio_concorrencia.retiradas (id, exemplar) VALUES (2, 10);
```

O prompt de B fica aguardando. Volte a A e use `COMMIT;`. B recebe a violação de unicidade. Como a transação em B já falhou, execute `ROLLBACK;` nela antes de seguir.

**Cenário 2, A desiste.** Em A, tente retirar outro exemplar e deixe a transação aberta.

```sql
BEGIN;
INSERT INTO laboratorio_concorrencia.retiradas (id, exemplar) VALUES (3, 20);
```

Em B, tente retirar o mesmo exemplar.

```sql
BEGIN;
INSERT INTO laboratorio_concorrencia.retiradas (id, exemplar) VALUES (4, 20);
```

Volte a A e execute `ROLLBACK;`. B volta com `INSERT 0 1`. Confirme B com `COMMIT;` e confira os registros finais.

```sql
SELECT id, exemplar FROM laboratorio_concorrencia.retiradas ORDER BY id;
DROP TABLE laboratorio_concorrencia.retiradas;
DROP SCHEMA laboratorio_concorrencia;
```

Saia com `\q` em cada sessão. Os registros restantes antes da limpeza têm IDs `1` e `4`. A disputa acontece porque o índice precisa saber o destino da escrita concorrente antes de aceitar ou rejeitar a próxima. No Circula, o adaptador traduz a violação do índice específico em conflito HTTP. A diferença entre esse laboratório e o smoke test do capítulo 15 é o controle do tempo. Aqui deixamos A aberta de propósito, de modo que podemos observar B esperando. [Verificações de unicidade no PostgreSQL](https://www.postgresql.org/docs/18/index-unique-checks.html)

## Onde entra a transação explícita

No Circula já usamos uma [transação explícita](https://learn.microsoft.com/en-us/ef/core/saving/transactions) para guardar a decisão até o fim da consulta de horários. Experimente explicar o problema de consultar primeiro e só depois inserir. Enquanto o INSERT aguarda, qual informação pode mudar?

Se uma futura retirada precisar registrar o empréstimo e uma mensagem de evento, as duas escritas precisam da mesma transação para que a gravação de apenas uma não conte como sucesso. Uma opção é criar as duas entidades e chamar `SaveChangesAsync` uma só vez. Uma transação explícita se torna útil, por exemplo, quando for preciso combinar SQL direto e vários saves, com decisão de commit ao final. Uma mensagem enviada por rede depois do commit tem sua própria garantia de entrega. Um padrão *outbox* grava primeiro o evento no mesmo banco e o publica em outro passo.

Observe a estrutura do nosso código. A aplicação chama o port de empréstimo após construir uma entidade válida. O adaptador sabe que a operação precisa ser atômica em relação ao catálogo. Colocar um teste `ExistsActiveLoan` como condição suficiente no caso de uso elevaria uma leitura a garantia que ela não tem. A responsabilidade da aplicação é escolher **o resultado** esperado. A implementação coordena os acessos concorrentes na fonte de verdade.

## Teste de caso de uso sem banco

Saia do `psql` antes de voltar a `dev` com `docker compose exec dev bash`. Os próximos comandos usam o SDK da imagem.

`RecordingStore` faz o papel de um espião de teste. Ele guarda o empréstimo que recebeu. Se o código do leitor for inválido, o que você espera encontrar em `Received`? Se for válido, quais espaços devem desaparecer?

O instante `Now` já contém 1.234 microssegundos além do segundo inteiro. O relógio devolve `Now` mais sete ticks, ou 700 nanossegundos. O caso de uso corta a fração menor que um microssegundo antes de chamar o adaptador. Esperamos `Now` tanto na entidade quanto no recibo. Um relógio que já devolvesse um instante redondo deixaria passar a remoção desse ajuste. A garantia de exclusividade continua dependendo do teste com o banco.

```bash
# dev
dotnet new xunit --framework net10.0 --output tests/Circula.Application.Tests
dotnet sln Circula.slnx add tests/Circula.Application.Tests/Circula.Application.Tests.csproj
dotnet add tests/Circula.Application.Tests reference src/Circula.Application
rm tests/Circula.Application.Tests/UnitTest1.cs
```

**Arquivo `tests/Circula.Application.Tests/CirculationTests.cs`**

```csharp
using Circula.Application.Circulation;
using Circula.Domain.Circulation;
using Xunit;

namespace Circula.Application.Tests;

public sealed class CirculationTests
{
    private static readonly DateTimeOffset Now =
        new DateTimeOffset(2026, 12, 14, 12, 0, 0, TimeSpan.Zero).AddTicks(12_340);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("leitor 42")]
    [InlineData("JOSÉ")]
    [InlineData("1234567890123456789012345678901")]
    public async Task InvalidCodeDoesNotReachTheStore(string? input)
    {
        var store = new RecordingStore();
        var useCases = new CirculationUseCases(store, new FixedClock());

        var result = await useCases.BorrowAsync(Guid.NewGuid(), input, CancellationToken.None);

        Assert.Equal(BorrowStatus.InvalidMemberCode, result.Status);
        Assert.Null(result.Receipt);
        Assert.Null(store.Received);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(30)]
    public async Task LengthIsCheckedAfterTrimming(int length)
    {
        var store = new RecordingStore();
        var useCases = new CirculationUseCases(store, new FixedClock());
        var code = new string('a', length);

        var result = await useCases.BorrowAsync(Guid.NewGuid(), $" {code} ", CancellationToken.None);

        Assert.Equal(BorrowStatus.Created, result.Status);
        Assert.Equal(code, store.Received?.MemberCode);
    }

    [Fact]
    public async Task BorrowPassesNormalizedCodeAndTimeToTheStore()
    {
        var store = new RecordingStore();
        var useCases = new CirculationUseCases(store, new FixedClock());
        var bookId = Guid.NewGuid();

        var result = await useCases.BorrowAsync(bookId, " LEITOR-87 ", CancellationToken.None);

        var received = Assert.IsType<Loan>(store.Received);
        Assert.Equal("LEITOR-87", received.MemberCode);
        Assert.Equal(bookId, received.BookId);
        Assert.Equal(BorrowStatus.Created, result.Status);
        Assert.Equal(Now, received.BorrowedAt);
        Assert.Equal(Now, result.Receipt?.BorrowedAt);

        await useCases.BorrowAsync(Guid.NewGuid(), "LEITOR-42", CancellationToken.None);
        Assert.Equal("LEITOR-42", store.Received?.MemberCode);
    }

    [Fact]
    public async Task ReturnPassesLoanIdAndTimeToTheStore()
    {
        var store = new RecordingStore();
        var useCases = new CirculationUseCases(store, new FixedClock());
        var loanId = Guid.NewGuid();

        var status = await useCases.ReturnAsync(loanId, CancellationToken.None);

        Assert.Equal(ReturnStatus.Returned, status);
        Assert.Equal(loanId, store.ReturnedId);
        Assert.Equal(Now, store.ReturnedAt);
    }

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now.AddTicks(7);
    }

    private sealed class RecordingStore : ILoanStore
    {
        public Loan? Received { get; private set; }

        public Task<BorrowResult> TryBorrowAsync(Loan loan, CancellationToken ct)
        {
            Received = loan;
            return Task.FromResult(new BorrowResult(BorrowStatus.Created, LoanReceipt.From(loan)));
        }

        public Task<LoanReceipt?> FindAsync(Guid id, CancellationToken ct) =>
            throw new NotSupportedException();

        public Guid? ReturnedId { get; private set; }
        public DateTimeOffset? ReturnedAt { get; private set; }

        public Task<ReturnStatus> ReturnAsync(Guid loanId, DateTimeOffset now, CancellationToken ct)
        {
            ReturnedId = loanId;
            ReturnedAt = now;
            return Task.FromResult(ReturnStatus.Returned);
        }
    }
}
```

```bash
# dev
dotnet test Circula.slnx
dotnet list src/Circula.Domain/Circula.Domain.csproj reference
dotnet list src/Circula.Application/Circula.Application.csproj reference
dotnet list src/Circula.Api/Circula.Api.csproj reference
```

Espere sete casos de domínio e dez de aplicação. Cada linha de `InlineData` conta como um caso. Compare os 30 caracteres cercados por espaços com os 31 algarismos. No primeiro pedido, os espaços das pontas saem antes da contagem. No segundo, a retirada precisa parar antes de chegar ao armazenamento. Se trocar `> 30` por `>= 30`, qual teste falha? Volte à condição original e confira o resultado.

O teste de devolução confere se o armazenamento recebeu o identificador do empréstimo e a hora com a mesma precisão da retirada. O teste `BorrowPassesNormalizedCodeAndTimeToTheStore` envia duas retiradas. Se o programa usasse `LEITOR-87` para todos os pedidos, acertaria a primeira comparação e falharia na segunda. Remova o segundo pedido por um instante e observe qual erro poderia passar despercebido. Restaure a verificação. Para conferir se o teste de precisão tem utilidade, troque temporariamente `return utc.AddTicks(-(utc.Ticks % 10));` por `return utc;` em `GetCurrentTime`. Repita o teste e procure os sete ticks a mais. Depois experimente `% 10_000` no lugar de `% 10`. Esse corte em milissegundos perde também 234 microssegundos que o recibo deveria conservar. Restaure o ajuste antes de prosseguir.

Na máquina, `./m test` verifica o comportamento. Para descobrir as dependências de um único projeto, repita a consulta com `./m dotnet list src/Circula.Application/Circula.Application.csproj reference`. Qual saída mudaria se alguém adicionasse ao projeto de aplicação uma referência à infraestrutura sem usá-la em nenhuma classe?

**Confira sua previsão.** A lista de `Circula.Application` passaria a mostrar `Circula.Infrastructure` ao lado de `Circula.Domain`. O comando lê as referências do projeto mesmo que nenhuma classe use a nova dependência. A infraestrutura já depende da aplicação. A seta de volta fecha um ciclo e o `dotnet restore` falha com `MSB4006`. Se você experimentou a mudança, remova apenas a referência à infraestrutura do arquivo `src/Circula.Application/Circula.Application.csproj`. Repita a listagem e o `dotnet restore` em `dev`. Espere só o domínio na lista e a restauração concluída.

Examine a direção das referências. Dentro da API, somente a composição em `Program.cs` importa os adaptadores. Endpoints usam os casos de uso e não consultam tabela alguma. Esse limite ajuda a revisar mudanças e a escrever testes com um banco real nas partes que precisam da garantia real.

## Exercício

Desenhe as duas operações concorrentes em duas colunas. Na primeira linha coloque `AnyAsync` em ambas. Faça a operação A inserir antes da B. Depois troque a ordem. Em qual ponto cada resposta pode ser enviada com segurança? Pense no que acontece caso a conexão caia depois do commit e antes de o cliente receber a resposta.

**Confira seu raciocínio.** As duas consultas de existência podem dizer sim. A confirmação da gravação permite responder 201. Quem perde a disputa pela chave de empréstimo ativo pode devolver 409 ao reconhecer aquela restrição. Se a conexão cair depois da confirmação, a retirada pode existir mesmo sem o cliente ter recebido o recibo. Uma nova tentativa que encontra conflito não identifica por si só quem venceu.
