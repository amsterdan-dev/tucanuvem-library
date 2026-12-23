using Circula.Application.Catalog;
using Circula.Application.Circulation;
using Circula.Domain.Catalog;

namespace Circula.Api;

public sealed record CreateBook(string? Title);
public sealed record CreateLoan(string? MemberCode);

public static class Endpoints
{
    public static void MapCatalog(this IEndpointRouteBuilder app, bool secure)
    {
        var books = app.MapGroup("/books");
        var loans = app.MapGroup("/loans");

        if (secure)
        {
            books.RequireAuthorization();
            loans.RequireAuthorization();
        }

        books.MapGet("/", ListBooks).Produces<Book[]>().ProducesValidationProblem();
        books.MapGet("/{id:guid}", FindBook).Produces<Book>().ProducesProblem(404);
        loans.MapGet("/{id:guid}", FindLoan).Produces<LoanReceipt>().ProducesProblem(404);

        var add = books.MapPost("/", AddBook).Produces<Book>(201).ProducesValidationProblem();
        var borrow = books.MapPost("/{id:guid}/loans", Borrow)
            .Produces<LoanReceipt>(201).ProducesValidationProblem().ProducesProblem(404).ProducesProblem(409);
        var giveBack = loans.MapPut("/{id:guid}/return", GiveBack)
            .Produces(204).ProducesProblem(404).ProducesProblem(409);

        if (secure)
        {
            add.RequireAuthorization("circulation-write");
            borrow.RequireAuthorization("circulation-write");
            giveBack.RequireAuthorization("circulation-write");
        }
    }

    private static async Task<IResult> ListBooks(
        CatalogUseCases catalog, CancellationToken ct, int offset = 0, int limit = 20)
    {
        if (offset < 0 || offset > 10_000 || limit is < 1 or > 100)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["pagination"] = ["Use offset de 0 a 10000 e limit de 1 a 100."]
            });
        }

        return TypedResults.Ok(await catalog.ListAsync(offset, limit, ct));
    }

    private static async Task<IResult> FindBook(Guid id, CatalogUseCases catalog, CancellationToken ct)
    {
        var book = await catalog.FindAsync(id, ct);
        return book is null ? TypedResults.NotFound() : TypedResults.Ok(book);
    }

    private static async Task<IResult> AddBook(CreateBook input, CatalogUseCases catalog, CancellationToken ct)
    {
        var book = await catalog.RegisterAsync(input.Title, ct);
        if (book is null)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["title"] = ["Use de 1 a 200 unidades UTF-16 após aparar espaços e remova caracteres nulos."]
            });
        }

        return TypedResults.Created($"/books/{book.Id}", book);
    }

    private static async Task<IResult> FindLoan(Guid id, CirculationUseCases circulation, CancellationToken ct)
    {
        var loan = await circulation.FindAsync(id, ct);
        return loan is null ? TypedResults.NotFound() : TypedResults.Ok(loan);
    }

    private static async Task<IResult> Borrow(
        Guid id, CreateLoan input, CirculationUseCases circulation, CancellationToken ct)
    {
        var result = await circulation.BorrowAsync(id, input.MemberCode, ct);
        return result.Status switch
        {
            BorrowStatus.Created when result.Receipt is { } loan =>
                TypedResults.Created($"/loans/{loan.Id}", loan),
            BorrowStatus.InvalidMemberCode => TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["memberCode"] = ["Use de 1 a 30 letras ASCII, números ou hífens."]
            }),
            BorrowStatus.MissingBook => TypedResults.NotFound(),
            BorrowStatus.InvalidClock =>
                TypedResults.Problem("O relógio do servidor antecede a última devolução.", statusCode: 409),
            BorrowStatus.AlreadyBorrowed =>
                TypedResults.Problem("O exemplar já saiu.", statusCode: StatusCodes.Status409Conflict),
            _ => throw new InvalidOperationException("Resultado de empréstimo inconsistente.")
        };
    }

    private static async Task<IResult> GiveBack(Guid id, CirculationUseCases circulation, CancellationToken ct) =>
        await circulation.ReturnAsync(id, ct) switch
        {
            ReturnStatus.Returned => TypedResults.NoContent(),
            ReturnStatus.MissingLoan => TypedResults.NotFound(),
            ReturnStatus.InvalidClock =>
                TypedResults.Problem("O relógio do servidor antecede o empréstimo.", statusCode: 409),
            _ => throw new InvalidOperationException("Resultado de devolução inconsistente.")
        };
}
