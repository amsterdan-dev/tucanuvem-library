static partial class Conector
{
    public static async Task Aula04(bool erro, string[] args)
    {
        await using var app = Servidor();
        VersaoUm(app, misturar: erro);
        using var http = await Cliente(app);
        var dados = await http.GetFromJsonAsync<JsonElement>("/v1/relatorios/7");
        int valor = dados.GetProperty("totalCentavos").GetInt32();
        if (valor < 0 || dados.GetProperty("id").GetInt32() != 7) throw new Exception("forma");
        var caixa = await Executar("caixa", app.Urls.Single());
        if (caixa.Codigo != 0) throw new Exception("contrato ilegível");
        Console.WriteLine($"estrutura aceita · cliente={caixa.Saida}");
        Exigir(caixa.Saida == "BRL 790" && valor == 500 + 210 + 80, "incluiu pendências");
    }
}
