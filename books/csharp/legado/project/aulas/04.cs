static partial class Legado
{
    delegate Task<Resposta> Consulta(int id);

    static void Balcao(WebApplication app, Consulta consultar)
    {
        app.MapGet("/fichas/{id:int}", async (int id) =>
        {
            var r = await consultar(id);
            return r.Codigo == 404 ? Results.NotFound() :
                Results.Text(r.Corpo,statusCode:r.Codigo);
        });
    }

    static Resposta Interpretar(string? selo) =>
        selo is null ? Ausente : selo.TrimEnd(' ') == "P" ? Sim : Nao;

    static async Task<Resposta> Anterior(int id)
    {
        await using var db = await Abrir();
        return Interpretar(await Valor(db,"select selo from ficha where id=$1",id) as string);
    }

    public static async Task Aula04(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Preparar(db);
        await using var app = Servidor();
        Balcao(app, async id =>
        {
            var resposta = await Anterior(id);
            return erro && resposta == Ausente ? Nao : resposta;
        });
        using var tela = await Cliente(app);
        int n = await Diferencas(tela,[Nao,Sim,Nao,Nao,Sim,Ausente]);
        Console.WriteLine($"divergências={n}");
        Exigir(n == 0, "diferenciar ausência e proibição");
    }
}
