using Execucao;
using Orcamentos;
using Xunit;

public class MapaTests
{
    [Theory]
    [InlineData(typeof(Proposta), "Execucao")]
    [InlineData(typeof(Ordem), "Orcamentos")]
    public void DominioNaoImportaOutroContexto(Type raiz, string vizinho)
    {
        var referencias = raiz.Assembly.GetReferencedAssemblies();
        string[] fora = [vizinho, "Aplicacao", "Dados", "Api", "Microsoft.Data.Sqlite"];
        Assert.DoesNotContain(referencias, r => fora.Contains(r.Name));
        Assert.DoesNotContain(raiz.GetProperties(), p => p.Name == "Aprovado");
    }
}
