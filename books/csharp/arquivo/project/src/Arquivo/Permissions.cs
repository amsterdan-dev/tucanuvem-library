using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

public record Actor(string Id, string Org, bool Admin)
{
    public static Actor? Lookup(string? id) => id switch
    {
        "ana" => new("ana", "azul", false),
        "leo" => new("leo", "azul", false),
        "rui" => new("rui", "azul", true),
        "bia" => new("bia", "verde", true),
        _ => null
    };

    public static Actor? From(ClaimsPrincipal user)
    {
        if (user.Identity?.AuthenticationType == Microsoft.AspNetCore.Identity.IdentityConstants.ApplicationScheme)
            return Lookup(user.FindFirstValue(ClaimTypes.NameIdentifier));
        if (user.Identity?.AuthenticationType != "Arquivo.Access") return null;
        if (user.FindFirstValue("iss") != Tokens.Issuer) return null;
        return user.FindFirstValue("azp") switch
        {
            "relatorio" => new("bot", "azul", false),
            "balcao" => Lookup(user.FindFirstValue("sub") switch
            {
                "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa1" => "ana",
                "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa2" => "leo",
                "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa3" => "rui",
                "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa4" => "bia",
                _ => null
            }),
            _ => null
        };
    }
}

public record Permission(string Name) : IAuthorizationRequirement
{
    public static readonly Permission Read = new("read");
    public static readonly Permission Export = new("export");
    public static readonly Permission Edit = new("edit");
    public static readonly Permission Share = new("share");
}

public sealed class PaperHandler : AuthorizationHandler<Permission, Paper>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext ctx,
        Permission need, Paper paper)
    {
        var who = Actor.From(ctx.User);
        if (who == null || who.Org != paper.Org) return Task.CompletedTask;
        var controls = who.Admin || who.Id == paper.Owner;
        var granted = need.Name switch
        {
            "read" when who.Id == "bot" => true,
            "read" or "edit" => controls || who.Id == paper.Guest,
            "export" or "share" => controls,
            _ => false
        };
        if (granted) ctx.Succeed(need);
        return Task.CompletedTask;
    }
}
