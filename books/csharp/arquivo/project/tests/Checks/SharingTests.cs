using System.Net;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public class SharingTests
{
    [Fact]
    public async Task RevogaSemEncerrarASessao()
    {
        await using var lab = new Lab();
        using var ana = lab.Browser();
        using var leo = lab.Browser();
        using var bia = lab.Browser();
        var ct = TestContext.Current.CancellationToken;
        async Task Expect(HttpClient client, string path, object body, HttpStatusCode expected)
        {
            using var result = await client.Post(path, body);
            Assert.Equal(expected, result.StatusCode);
        }
        await Expect(ana, "/conta/entrar", await lab.Invite("ana"), HttpStatusCode.NoContent);
        await Expect(leo, "/conta/entrar", await lab.Invite("leo"), HttpStatusCode.NoContent);
        await Expect(bia, "/conta/entrar", await lab.Invite("bia"), HttpStatusCode.NoContent);
        const string share = "/documentos/1/convite";
        const string edit = "/documentos/1/titulo";
        await Expect(bia, edit, new Rename("Outra"), HttpStatusCode.NotFound);
        await Expect(ana, share, new Invite("bia"), HttpStatusCode.BadRequest);
        await Expect(ana, share, new Invite("leo"), HttpStatusCode.NoContent);
        Assert.Single(JsonNode.Parse(await leo.GetStringAsync("/documentos", ct))!.AsArray());
        Assert.Equal("[]", await leo.GetStringAsync("/documentos/exportar", ct));
        await Expect(leo, share, new Invite("rui"), HttpStatusCode.NotFound);
        await Expect(leo, edit, new Rename("Revisada"), HttpStatusCode.NoContent);
        await Expect(ana, share, new Invite(null), HttpStatusCode.NoContent);
        await Expect(leo, edit, new Rename("Tardia"), HttpStatusCode.NotFound);
        Assert.Equal("[]", await leo.GetStringAsync("/documentos", ct));
        using var scope = lab.Services.CreateScope();
        var paper = await scope.ServiceProvider.GetRequiredService<Registry>()
            .Papers.AsNoTracking().SingleAsync(p => p.Id == 1, ct);
        Assert.Equal("Revisada", paper.Title);
        Assert.Null(paper.Guest);
        Assert.Equal(3, paper.Revision);
    }

    [Fact]
    public async Task DecisaoAntigaNaoSobrescreveRevogacao()
    {
        await using var lab = new Lab();
        using var a = lab.Services.CreateScope();
        using var b = lab.Services.CreateScope();
        var ct = TestContext.Current.CancellationToken;
        var owner = a.ServiceProvider.GetRequiredService<Registry>();
        var editor = b.ServiceProvider.GetRequiredService<Registry>();
        var paper = await owner.Papers.SingleAsync(p => p.Id == 1, ct);
        paper.Guest = "leo";
        paper.Revision++;
        await owner.SaveChangesAsync(ct);
        var copy = await editor.Papers.SingleAsync(p => p.Id == 1, ct);
        paper.Guest = null;
        paper.Revision++;
        await owner.SaveChangesAsync(ct);
        copy.Title = "Tardia";
        copy.Revision++;
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => editor.SaveChangesAsync(ct));
    }
}
