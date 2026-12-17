using System.Net;
using System.Text.Json.Nodes;
using Xunit;

public class ReadingTests
{
    [Theory]
    [InlineData("ana", 1, "Ata da escola")]
    [InlineData("rui", 1, "Ata da escola")]
    [InlineData("bia", 2, "Folha da oficina")]
    [InlineData("leo", 0, "")]
    public async Task LimitesDaPasta(string name, int visible, string title)
    {
        await using var lab = new Lab();
        using var http = lab.Browser();
        var ct = TestContext.Current.CancellationToken;
        using var login = await http.Post("/conta/entrar", await lab.Invite(name));
        Assert.Equal(HttpStatusCode.NoContent, login.StatusCode);

        var one = new JsonObject { ["id"] = visible, ["title"] = title };
        foreach (var path in new[] { "/documentos", "/documentos/exportar" })
        {
            var items = JsonNode.Parse(await http.GetStringAsync(path, ct))!.AsArray();
            if (visible == 0) Assert.Empty(items);
            else Assert.True(JsonNode.DeepEquals(one, Assert.Single(items)));
        }
        foreach (var id in new[] { 1, 2, 99 })
        {
            using var view = await http.GetAsync($"/documentos/{id}", ct);
            var text = await view.Content.ReadAsStringAsync(ct);
            if (id == visible)
            {
                Assert.Equal(HttpStatusCode.OK, view.StatusCode);
                Assert.True(JsonNode.DeepEquals(one, JsonNode.Parse(text)));
            }
            else
            {
                Assert.Equal(HttpStatusCode.NotFound, view.StatusCode);
                Assert.Empty(text);
            }
        }
    }
}
