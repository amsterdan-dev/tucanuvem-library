using Microsoft.AspNetCore.Hosting;
using Infra;
using Microsoft.AspNetCore.Mvc.Testing;

public sealed class Cenario : WebApplicationFactory<Program>
{
    public string Arquivo { get; } = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.db");
    public Banco Banco => new Banco(Arquivo).Preparar();

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseSetting("ArquivoReembolsos", Arquivo);

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) File.Delete(Arquivo);
    }

    public HttpClient Cliente(string pessoa = "lia")
    {
        var http = CreateClient();
        http.DefaultRequestHeaders.Add("X-Operador", pessoa);
        return http;
    }
}
