static partial class Viagem
{
    static async Task<string> Compensar(HttpClient hotel, string id, bool fora, bool erro = false)
    {
        string de = await Estado("central", id);
        if (de == "estornar")
        {
            if (fora && !erro) return de;
            if (!fora)
            {
                await Mudar("caixa", id, "pago", "estornado");
                if (await Estado("caixa", id) != "estornado") return de;
            }
            await Mudar("central", id, de, "liberar");
        }
        else if (de == "liberar")
        {
            using var r = await hotel.DeleteAsync("/quartos/" + id);
            if (r.IsSuccessStatusCode) await Mudar("central", id, de, "cancelada");
        }
        return await Estado("central", id);
    }

    public static async Task Aula12(bool erro, string[] args)
    {
        await Preparar();
        await using var h = Hotel();
        using var hotel = await Cliente(h);
        await using var onibus = await Terminal(true);
        for (int i = 0; i < 3; i++) await Avancar(hotel, onibus.Urls.Single(), "V7");
        string pausa = await Compensar(hotel, "V7", true, erro);
        await Compensar(hotel, "V7", false);
        await Compensar(hotel, "V7", false);
        string fim = await Compensar(hotel, "V7", false);
        var caixa = await Estado("caixa", "V7");
        Console.WriteLine($"pausa={pausa} fim={fim} caixa={caixa}");
        Exigir(pausa == "estornar" && fim == "cancelada" && caixa == "estornado" &&
               await Estado("hotel", "V7") == "livre", "dívida escondida");
    }
}
