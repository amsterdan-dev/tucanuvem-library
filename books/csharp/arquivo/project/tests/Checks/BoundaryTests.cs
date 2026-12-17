using Xunit;

public class BoundaryTests
{
    [Theory]
    [InlineData("/pronto", 200)]
    [InlineData("/eu", 401)]
    public async Task PortaDeEntrada(string path, int status)
    {
        await using var app = new Lab();
        using var http = app.CreateClient(new()
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });
        using var result = await http.GetAsync(path, TestContext.Current.CancellationToken);
        Assert.Equal(status, (int)result.StatusCode);
        Assert.True(result.Headers.CacheControl?.NoStore);
        Assert.Null(result.Headers.Location);
    }
}
