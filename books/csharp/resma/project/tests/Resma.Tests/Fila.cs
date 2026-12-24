using Microsoft.AspNetCore.Http;

public class Fila
{
    [Fact]
    public async Task DevolveVaga()
    {
        var c = new Cota(new("assistido"));
        var ct = TestContext.Current.CancellationToken;
        var porta = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var primeira = c.Usar("Aurora", async t => {
            await porta.Task.WaitAsync(t);
            return Results.Ok();
        }, ct);
        static Task<IResult> Livre(CancellationToken _) => Task.FromResult(Results.Ok());
        static int? Codigo(IResult r) => ((IStatusCodeHttpResult)r).StatusCode;
        Assert.Equal(429, Codigo(await c.Usar("Aurora", Livre, ct)));
        Assert.Equal(200, Codigo(await c.Usar("Maré", Livre, ct)));
        porta.SetResult();
        await primeira;
        Assert.Equal(200, Codigo(await c.Usar("Aurora", Livre, ct)));
    }
}
