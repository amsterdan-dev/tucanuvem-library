static partial class Conector
{
    const string Rota = "/v1/relatorios/{id}";
    public static Task Aula01(bool erro, string[] args)
    {
        string texto = Arquivo("contratos/v1.json");
        if (erro) texto = texto.Replace("centavos de real", "unidades");
        using var contrato = JsonDocument.Parse(texto);
        var raiz = contrato.RootElement;
        var op = raiz.GetProperty("paths").GetProperty(Rota).GetProperty("get");
        var tipo = raiz.GetProperty("components").GetProperty("schemas").GetProperty("Fechamento");
        var campo = tipo.GetProperty("properties").GetProperty("totalCentavos");
        string regra = campo.GetProperty("description").GetString()!;
        Console.WriteLine($"{op.GetProperty("operationId")} · {regra}");
        Exigir(regra.Contains("centavos de real") && regra.Contains("sem as pendentes"),
                "unidade ausente");
        return Task.CompletedTask;
    }
}
