using System.Xml.Linq;
using Aplicacao.Solicitacoes;
using Dominio;
using Importacao;
using Xunit;

public class MapaTests
{
    [Theory]
    [InlineData("Dominio", "")]
    [InlineData("Aplicacao", "../Dominio/Dominio.csproj")]
    [InlineData("Importacao", "../Aplicacao/Aplicacao.csproj")]
    public void DeclaracoesDoProjeto(string nome, string esperado)
    {
        var pasta = new DirectoryInfo(AppContext.BaseDirectory);
        while (pasta is not null && !File.Exists(Path.Combine(pasta.FullName, "Reembolsos.slnx")))
            pasta = pasta.Parent;
        Assert.NotNull(pasta);
        var xml = XDocument.Load(Path.Combine(pasta.FullName, "src", nome, nome + ".csproj"));
        Assert.Equal("Microsoft.NET.Sdk", xml.Root!.Attribute("Sdk")?.Value);
        var referencias = xml.Descendants("ProjectReference")
            .Select(elemento => elemento.Attribute("Include")!.Value);
        Assert.Equal(esperado, string.Join(",", referencias));
        Assert.Empty(xml.Descendants("FrameworkReference"));
        Assert.Empty(xml.Descendants("PackageReference"));
    }

    [Theory]
    [InlineData(typeof(Despesa))]
    [InlineData(typeof(Solicitar))]
    [InlineData(typeof(Importar))]
    public void DependenciasUsadas(Type amostra)
    {
        var nome = amostra.Assembly.GetName().Name;
        var referencias = amostra.Assembly.GetReferencedAssemblies();
        Assert.All(referencias, referencia =>
        {
            var alvo = referencia.Name!;
            var permitido = alvo.StartsWith("System.", StringComparison.Ordinal)
                || nome == "Aplicacao" && alvo == "Dominio"
                || nome == "Importacao" && alvo is "Aplicacao" or "Dominio";
            Assert.True(permitido, $"{nome} usa {alvo}");
        });
    }
}
