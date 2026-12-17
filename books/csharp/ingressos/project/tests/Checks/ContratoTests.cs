using System.Net;
using System.Net.Http.Json;
using Xunit;

public class ContratoTests
{
    [Theory]
    [InlineData("""{"operacao":"625c3f6c-0a34-42d2-b568-96f8adb35e22","lugar":3}""")]
    [InlineData("""{"lugar":3,"esperada":0}""")]
    [InlineData("""{"operacao":"625c3f6c-0a34-42d2-b568-96f8adb35e22","esperada":0}""")]
    public async Task CamposObrigatorios(string json)
    {
        await using var app = new Ensaio();
        using var http = app.CreateClient();
        using var corpo = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
        var r = await http.PostAsync($"/sessoes/{Guid.NewGuid()}/comandos",
            corpo, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }
}
