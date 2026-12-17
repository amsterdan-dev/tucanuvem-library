using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

public record Rename(string? Title);
public record Invite([property: System.Text.Json.Serialization.JsonRequired] string? Guest);

public static class Changes
{
    public static void MapChanges(this RouteGroupBuilder group, bool bearer)
    {
        var edits = group.MapGroup("/{id:int}");
        if (bearer) edits.RequireAuthorization("writer");
        else edits.AddEndpointFilter(Accounts.Check);
        edits.MapPost("/titulo", (int id, Rename input, ClaimsPrincipal user, Registry db,
            IAuthorizationService auth, CancellationToken ct) =>
            Apply(id, user, db, auth, Permission.Edit, paper =>
            {
                if (string.IsNullOrWhiteSpace(input.Title) || input.Title.Length > 100)
                    return false;
                paper.Title = input.Title.Trim();
                return true;
            }, ct));

        edits.MapPost("/convite", (int id, Invite input, ClaimsPrincipal user, Registry db,
            IAuthorizationService auth, CancellationToken ct) =>
            Apply(id, user, db, auth, Permission.Share, paper =>
            {
                if (input.Guest != null && Actor.Lookup(input.Guest)?.Org != paper.Org)
                    return false;
                paper.Guest = input.Guest;
                return true;
            }, ct));
    }

    private static async Task<IResult> Apply(int id, ClaimsPrincipal user, Registry db,
        IAuthorizationService auth, Permission need, Func<Paper, bool> change, CancellationToken ct)
    {
        var paper = await db.Papers.FindAsync([id], ct);
        if (paper == null || !(await auth.AuthorizeAsync(user, paper, need)).Succeeded)
            return Results.NotFound();
        if (!change(paper)) return Results.BadRequest();
        paper.Revision++;
        try
        {
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        }
        catch (DbUpdateConcurrencyException)
        {
            return Results.Conflict();
        }
    }
}
