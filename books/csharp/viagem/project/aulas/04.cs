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
        var chave = erro ? "V8" : "V7";
        using var repetida = await http.PutAsync("/quartos/" + chave, null);
        await using var db = await Abrir("hotel");
        long n = (long)(await Valor(db, "SELECT count(*) FROM mov"))!;
        Console.WriteLine($"perda={perdeu} visitas={visitas} reservas={n}");
        Exigir(perdeu && visitas == 2 && (int)repetida.StatusCode == 200 && n == 1,
               "reserva repetida");
    }
}
