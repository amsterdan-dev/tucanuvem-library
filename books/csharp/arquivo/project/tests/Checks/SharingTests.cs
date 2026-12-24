using System.Net;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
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
        async Task CheckPaper(string title, string? guest, int revision)
        {
            using var check = lab.Services.CreateScope();
            var stored = await check.ServiceProvider.GetRequiredService<Registry>()
                .Papers.AsNoTracking().SingleAsync(p => p.Id == 1, ct);
            Assert.Equal(title, stored.Title);
            Assert.Equal(guest, stored.Guest);
            Assert.Equal(revision, stored.Revision);
        }
        async Task CheckReading(HttpStatusCode status, string? title = null)
        {
            using var result = await leo.GetAsync("/documentos/1", ct);
            Assert.Equal(status, result.StatusCode);
            if (title == null) return;
            var doc = JsonNode.Parse(await result.Content.ReadAsStringAsync(ct))!;
            Assert.Equal(1, doc["id"]!.GetValue<int>());
            Assert.Equal(title, doc["title"]!.GetValue<string>());
        }
        const string share = "/documentos/1/convite";
        const string edit = "/documentos/1/titulo";
        await CheckReading(HttpStatusCode.NotFound);
        await Expect(bia, edit, new Rename("Outra"), HttpStatusCode.NotFound);
        await CheckPaper("Ata da escola", null, 0);
        await Expect(ana, share, new Invite("bia"), HttpStatusCode.BadRequest);
        await CheckPaper("Ata da escola", null, 0);
        await Expect(ana, share, new Invite("leo"), HttpStatusCode.NoContent);
        await Expect(ana, share, new { }, HttpStatusCode.BadRequest);
        await CheckPaper("Ata da escola", "leo", 1);
        await CheckReading(HttpStatusCode.OK, "Ata da escola");
        Assert.Single(JsonNode.Parse(await leo.GetStringAsync("/documentos", ct))!.AsArray());
        Assert.Equal("[]", await leo.GetStringAsync("/documentos/exportar", ct));
        await Expect(leo, share, new Invite("rui"), HttpStatusCode.NotFound);
        await CheckPaper("Ata da escola", "leo", 1);
        await Expect(leo, edit, new Rename("Revisada"), HttpStatusCode.NoContent);
        await CheckPaper("Revisada", "leo", 2);
        await CheckReading(HttpStatusCode.OK, "Revisada");
        await Expect(ana, share, new Invite(null), HttpStatusCode.NoContent);
        await CheckPaper("Revisada", null, 3);
        await CheckReading(HttpStatusCode.NotFound);
        await Expect(leo, edit, new Rename("Tardia"), HttpStatusCode.NotFound);
        Assert.Equal("[]", await leo.GetStringAsync("/documentos", ct));
        await CheckPaper("Revisada", null, 3);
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

    private sealed class Pause : SaveChangesInterceptor
    {
        public TaskCompletionSource Waiting { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Resume { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData data, InterceptionResult<int> result, CancellationToken ct = default)
        {
            if (data.Context!.ChangeTracker.Entries<Paper>()
                .Any(x => x.State == EntityState.Modified && x.Entity.Title == "Em espera"))
            {
                Waiting.TrySetResult();
                await Resume.Task.WaitAsync(TimeSpan.FromSeconds(30), ct);
            }
            return result;
        }
    }

    [Fact]
    public async Task ConflitoDuranteAEdicaoERecusaNaTentativaSeguinte()
    {
        var ct = TestContext.Current.CancellationToken;
        var pause = new Pause();
        await using var lab = new Lab { Hook = pause };
        using var ana = lab.Browser();
        using var leo = lab.Browser();
        const string share = "/documentos/1/convite";
        const string edit = "/documentos/1/titulo";
        using var owner = await ana.Post("/conta/entrar", await lab.Invite("ana"));
        using var guest = await leo.Post("/conta/entrar", await lab.Invite("leo"));
        owner.EnsureSuccessStatusCode();
        guest.EnsureSuccessStatusCode();
        using var invite = await ana.Post(share, new Invite("leo"));
        Assert.Equal(HttpStatusCode.NoContent, invite.StatusCode);
        var pending = leo.Post(edit, new Rename("Em espera"));
        try
        {
            await pause.Waiting.Task.WaitAsync(TimeSpan.FromSeconds(30), ct);
            using var revoke = await ana.Post(share, new Invite(null));
            Assert.Equal(HttpStatusCode.NoContent, revoke.StatusCode);
        }
        finally
        {
            pause.Resume.TrySetResult();
        }
        using var conflict = await pending;
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        using var retry = await leo.Post(edit, new Rename("Tardia"));
        Assert.Equal(HttpStatusCode.NotFound, retry.StatusCode);
        using var check = lab.Services.CreateScope();
        var paper = await check.ServiceProvider.GetRequiredService<Registry>()
            .Papers.AsNoTracking().SingleAsync(p => p.Id == 1, ct);
        Assert.Equal("Ata da escola", paper.Title);
        Assert.Null(paper.Guest);
        Assert.Equal(2, paper.Revision);
    }
}
