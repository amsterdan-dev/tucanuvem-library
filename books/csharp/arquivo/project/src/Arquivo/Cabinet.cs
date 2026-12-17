using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

public static class Cabinet
{
    public static void Seed(Registry db)
    {
        db.Papers.AddRange(
            new Paper { Id = 1, Org = "azul", Owner = "ana", Title = "Ata da escola" },
            new Paper { Id = 2, Org = "verde", Owner = "bia", Title = "Folha da oficina" });
        db.SaveChanges();
    }

    public static void MapPapers(this RouteGroupBuilder group, bool bearer = false)
    {
        group.MapChanges(bearer);
        group.MapGet("/{id:int}", async Task<IResult> (int id, ClaimsPrincipal user,
            Registry db, IAuthorizationService auth, CancellationToken ct) =>
        {
            var paper = await db.Papers.FindAsync([id], ct);
            if (paper == null || !(await auth.AuthorizeAsync(user, paper, Permission.Read)).Succeeded)
                return Results.NotFound();
            return Results.Ok(new { paper.Id, paper.Title });
        });
        group.MapGet("", (ClaimsPrincipal user, Registry db, IAuthorizationService auth,
            CancellationToken ct) => Visible(Permission.Read, user, db, auth, ct));
        group.MapGet("/exportar", (ClaimsPrincipal user, Registry db, IAuthorizationService auth,
            CancellationToken ct) => Visible(Permission.Export, user, db, auth, ct));
    }

    private static async Task<IResult> Visible(Permission need, ClaimsPrincipal user, Registry db,
        IAuthorizationService auth, CancellationToken ct)
    {
        if (Actor.From(user) is not { } who) return Results.NotFound();
        var rows = await db.Papers.AsNoTracking().Where(p => p.Org == who.Org)
            .OrderBy(p => p.Id).ToListAsync(ct);
        var output = new List<object>();
        foreach (var paper in rows)
            if ((await auth.AuthorizeAsync(user, paper, need)).Succeeded)
                output.Add(new { paper.Id, paper.Title });
        return Results.Ok(output);
    }
}
