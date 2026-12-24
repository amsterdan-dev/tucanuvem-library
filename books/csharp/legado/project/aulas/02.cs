static partial class Legado
{
    static async Task Turno(int id, string selo)
    {
        await using var direta = await Abrir();
        int n = await Alterar(direta,"update ficha set selo=$1 where id=$2",selo,id);
        Exigir(n == 1, "achar a ficha");
    }

    public static async Task Aula02(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Preparar(db);
        await using var app = Servidor();
        Herdado(app);
        using var tela = await Cliente(app);
        var antes = await Ler(tela,41);
        await Turno(41,"P ");
        var depois = erro ? antes : await Ler(tela,41);
        Console.WriteLine($"{antes} -> {depois}");
        if (antes != new Resposta(200, "NAO") ||
            (erro && (depois != antes || await Ler(tela,41) != new Resposta(200, "SIM"))))
            throw new Exception("controle do turno");
        Exigir(depois == new Resposta(200, "SIM"), "enxergar a gravação do turno");
    }
}
