static partial class Viagem
{
    public static async Task Aula04(bool erro, string[] args)
    {
        await Preparar();
        int visitas = 0;
        await using var app = Hotel(depois: c =>
        {
            if (Interlocked.Increment(ref visitas) == 1) c.Abort();
        });
        using var http = await Cliente(app);
        bool perdeu = false;
        try { using var r = await http.PutAsync("/quartos/V7", null); }
        catch (HttpRequestException) { perdeu = true; }
        var antes = await Estado("hotel","V7");
        Console.WriteLine($"antes da repetição={antes}");
        var chave = erro ? "V8" : "V7";
        using var repetida = await http.PutAsync("/quartos/" + chave, null);
        await using var db = await Abrir("hotel");
        long n = (long)(await Valor(db, "SELECT count(*) FROM mov"))!;
        Console.WriteLine($"perda={perdeu} visitas={visitas} reservas={n}");
        if (!perdeu || visitas != 2 || await Estado("hotel","V7") != "reservado" ||
            (erro && (antes != "reservado" || (int)repetida.StatusCode != 201 || n != 2 || await Estado("hotel","V8") != "reservado")))
            throw new Exception("controle da repetição");
        Exigir(antes == "reservado" && (int)repetida.StatusCode == 200 && n == 1,
               "reserva repetida");
    }
}
