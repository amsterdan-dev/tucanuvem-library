using System.Collections.Concurrent;
using Microsoft.AspNetCore.Identity;

public record Ask(string User);
public record Reset(string User, string Code, string NewPassword);

public sealed class Mailbox
{
    private readonly ConcurrentDictionary<string, string> pending = new();
    public void Send(string address, string code) => pending[address] = code;
    public string Receive(string address) =>
        pending.TryRemove(address, out var code) ? code : throw new InvalidOperationException();
}

public static class Recovery
{
    public static void MapRecovery(this RouteGroupBuilder account)
    {
        account.MapPost("/recuperar", async (Ask input, UserManager<Member> users, Mailbox mail) =>
        {
            var member = await users.FindByNameAsync(input.User);
            if (member is { EmailConfirmed: true, Email: not null })
                mail.Send(member.Email, await users.GeneratePasswordResetTokenAsync(member));
            return Results.Accepted();
        }).AllowAnonymous();

        account.MapPost("/redefinir", async Task<IResult> (Reset input, UserManager<Member> users) =>
        {
            var member = await users.FindByNameAsync(input.User);
            if (member == null || !member.EmailConfirmed) return Results.BadRequest();
            var result = await users.ResetPasswordAsync(member, input.Code, input.NewPassword);
            return result.Succeeded ? Results.NoContent() : Results.BadRequest();
        }).AllowAnonymous();
    }
}
