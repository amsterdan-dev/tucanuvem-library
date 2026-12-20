static partial class Viagem
{
    static async Task<string> Compensar(HttpClient hotel, string id, bool fora, bool erro = false,
                                         bool pararAntesDeRegistrar = false, Action? semCaixa = null)
    {
        string de = await Estado("central", id);
        if (de == "estornar")
        {
            if (fora && !erro)
            {
                semCaixa?.Invoke();
                return de;
            }
            if (!fora)
            {
                await Mudar("caixa", id, "pago", "estornado");
                if (await Estado("caixa", id) != "estornado") return de;
            }
            if (pararAntesDeRegistrar) return de;
            await Mudar("central", id, de, "liberar");
        }
        else if (de == "liberar")
        {
            using var r = await hotel.DeleteAsync("/quartos/" + id);
            if (r.IsSuccessStatusCode && !pararAntesDeRegistrar)
                await Mudar("central", id, de, "cancelada");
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
        for (int i = 0; i < 3; i++) await Avancar(hotel, onibus.Urls.Single(), "V8");
        if (await Compensar(hotel, "V8", false, pararAntesDeRegistrar: true) != "estornar" ||
            await Estado("central", "V8") != "estornar" || await Estado("caixa", "V8") != "estornado" ||
            await Estado("hotel", "V8") != "reservado") throw new Exception("após o estorno");
        if (await Compensar(hotel, "V8", false) != "liberar" ||
            await Compensar(hotel, "V8", false, pararAntesDeRegistrar: true) != "liberar" ||
            await Estado("central", "V8") != "liberar" || await Estado("hotel", "V8") != "livre")
            throw new Exception("após a liberação");
        if (await Compensar(hotel, "V8", false) != "cancelada" ||
            await Estado("hotel", "V8") != "livre" || await Estado("caixa", "V8") != "estornado")
            throw new Exception("retomada incompleta");
        await Iniciar("hotel", "V9", "reservado");
        await Iniciar("central", "V9", "estornar");
        if (await Compensar(hotel, "V9", false) != "estornar" ||
            await Estado("central", "V9") != "estornar" || await Estado("caixa", "V9") != "ausente" ||
            await Estado("hotel", "V9") != "reservado") throw new Exception("estorno sem registro");
        var caixa = await Estado("caixa", "V7");
        Console.WriteLine($"pausa={pausa} fim={fim} caixa={caixa}");
        Exigir(pausa == "estornar" && fim == "cancelada" && caixa == "estornado" &&
               await Estado("hotel", "V7") == "livre", "dívida escondida");
    }
}
