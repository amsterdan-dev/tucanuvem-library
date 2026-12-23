#:property PublishAot=false
#:project ../src/Circula.Infrastructure/Circula.Infrastructure.csproj
using System.Net;
using System.Net.Http.Json;
using Circula.Application.Circulation;
using Circula.Domain.Catalog;
using Circula.Domain.Circulation;
using Circula.Infrastructure;
using Circula.Infrastructure.Circulation;
using Microsoft.EntityFrameworkCore;

var connection = Environment.GetEnvironmentVariable("ConnectionStrings__Circula");
var options = new DbContextOptionsBuilder<CirculaDb>().UseNpgsql(connection).Options;
await using var db = new CirculaDb(options);
var book = new Book(Guid.NewGuid(), "O relógio do balcão");
db.Books.Add(book);
await db.SaveChangesAsync();
var memory = new MemoryCatalog();
await memory.AddAsync(book, default);

var noon = new DateTimeOffset(DateTime.UtcNow.Date.AddDays(1).AddHours(12));
var returned = noon.AddMinutes(10);
foreach (var store in new ILoanStore[] { memory, new PostgresLoanStore(db) })
{
    var first = new Loan(Guid.NewGuid(), book.Id, "A", noon);
    if ((await store.TryBorrowAsync(first, default)).Status != BorrowStatus.Created ||
        await store.ReturnAsync(first.Id, returned, default) != ReturnStatus.Returned)
        throw new InvalidOperationException("Confira a retirada e a devolução de controle.");

    var early = new Loan(Guid.NewGuid(), book.Id, "B", noon.AddMinutes(5));
    var rejected = await store.TryBorrowAsync(early, default);
    if (rejected.Status != BorrowStatus.InvalidClock || rejected.Receipt is not null ||
        await store.FindAsync(early.Id, default) is not null)
        throw new InvalidOperationException("A retirada das 12h05 deveria ser recusada sem recibo.");

    var next = new Loan(Guid.NewGuid(), book.Id, "C", returned);
    var accepted = await store.TryBorrowAsync(next, default);
    var expected = new LoanReceipt(next.Id, book.Id, returned, null);
    if (accepted.Status != BorrowStatus.Created || accepted.Receipt != expected ||
        await store.FindAsync(next.Id, default) != expected)
        throw new InvalidOperationException("A retirada das 12h10 deveria gerar um recibo em aberto.");

    if (await store.ReturnAsync(next.Id, noon, default) != ReturnStatus.InvalidClock ||
        await store.FindAsync(next.Id, default) != expected)
        throw new InvalidOperationException("Uma devolução antecipada alterou o recibo ou não foi recusada.");

    if (store is PostgresLoanStore)
        await CheckHttpAsync(store, expected);

    Console.WriteLine($"OK — {store.GetType().Name} recusou 12h05 e aceitou 12h10.");
}

static async Task CheckHttpAsync(ILoanStore store, LoanReceipt open)
{
    var address = new Uri(Environment.GetEnvironmentVariable("BASE")!);
    if (!address.IsLoopback)
        throw new InvalidOperationException("Use a API local do ensaio.");
    using var client = new HttpClient { BaseAddress = address, Timeout = TimeSpan.FromSeconds(15) };
    client.DefaultRequestHeaders.Authorization = new("Bearer", Environment.GetEnvironmentVariable("WRITE_TOKEN"));

    var path = $"/loans/{open.Id}/return";
    using var earlyReturn = await client.PutAsync(path, null);
    if (earlyReturn.StatusCode != HttpStatusCode.Conflict ||
        await store.FindAsync(open.Id, default) != open)
        throw new InvalidOperationException($"PUT antecipado esperava 409 e recibo aberto. HTTP {(int)earlyReturn.StatusCode}.");

    if (await store.ReturnAsync(open.Id, open.BorrowedAt, default) != ReturnStatus.Returned)
        throw new InvalidOperationException("Falhou a devolução no instante da retirada.");
    var closed = open with { ReturnedAt = open.BorrowedAt };
    using var repeat = await client.PutAsync(path, null);
    if (repeat.StatusCode != HttpStatusCode.NoContent ||
        await store.FindAsync(open.Id, default) != closed)
        throw new InvalidOperationException("Repetir a devolução deveria preservar o recibo e responder 204.");

    using var earlyLoan = await client.PostAsJsonAsync(
        $"/books/{open.BookId}/loans", new { memberCode = "D" });
    if (earlyLoan.StatusCode != HttpStatusCode.Conflict)
        throw new InvalidOperationException($"POST antecipado esperava 409. HTTP {(int)earlyLoan.StatusCode}.");
    Console.WriteLine("OK — PUT antecipado 409, repetição 204 e POST antecipado 409.");
}
