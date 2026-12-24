static partial class Viagem
{
    static async Task<string> Compensar(HttpClient hotel, string id, bool fora, bool erro = false,
                                         bool pararAntesDeRegistrar = false, Func<Task>? semCaixa = null)
    {
        ConferirId(id);
        string de = await Estado("central", id);
        if (de == "estornar")
        {
            if (fora && !erro)
            {
                if (semCaixa is not null) await semCaixa();
                return await Estado("central", id);
            }
            if (!fora)
            {
                await Mudar("caixa", id, "pago", "estornado");
                if (await Estado("caixa", id) != "estornado") return await Estado("central", id);
            }
            if (pararAntesDeRegistrar) return await Estado("central", id);
            await Mudar("central", id, de, "liberar");
        }
        else if (de == "liberar")
        {
            using var r = await hotel.DeleteAsync("/quartos/" + id);
            if (r.StatusCode == HttpStatusCode.NoContent && !pararAntesDeRegistrar)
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
        try
        {
            await Compensar(hotel, "V7?extra", false);
            throw new Exception("aceitou uma chave ambígua na compensação");
        }
        catch (ArgumentException ex) when (ex.ParamName == "id") {}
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
        for (int i = 0; i < 3; i++) await Avancar(hotel, onibus.Urls.Single(), "V10");
        string? colega = null;
        var retorno = await Compensar(hotel, "V10", true,
            semCaixa: async () => { colega = await Compensar(hotel, "V10", false); });
        Console.WriteLine($"estorno em paralelo={colega}/{retorno}");
        if (colega != "liberar" || retorno != colega || await Estado("central","V10") != colega ||
            await Estado("caixa","V10") != "estornado" || await Estado("hotel","V10") != "reservado")
            throw new Exception("etapa antiga após o estorno");
        await Iniciar("caixa","V11","estornado");
        await Iniciar("central","V11","liberar");
        await using var fila = HotelEmEspera();
        using var espera = await Cliente(fila);
        if (await Compensar(hotel,"V11",false) != "liberar" || await Estado("central","V11") != "liberar" ||
            await Estado("hotel","V11") != "ausente") throw new Exception("liberação sem quarto");
        await Iniciar("hotel","V11","reservado");
        if (await Compensar(espera,"V11",false) != "liberar" || await Estado("central","V11") != "liberar" ||
            await Estado("hotel","V11") != "reservado") throw new Exception("liberação ainda em fila");
        if (await Compensar(hotel,"V11",false) != "cancelada" || await Estado("central","V11") != "cancelada" ||
            await Estado("hotel","V11") != "livre") throw new Exception("liberação após conferência");
        var caixa = await Estado("caixa", "V7");
        Console.WriteLine($"pausa={pausa} fim={fim} caixa={caixa}");
        if (await Estado("onibus","V7") != "recusada" || await Estado("central","V7") != fim ||
            (erro && (pausa != "liberar" || fim != "cancelada" || caixa != "pago" ||
                      await Estado("hotel","V7") != "livre")))
            throw new Exception("controle do estorno");
        Exigir(pausa == "estornar" && fim == "cancelada" && caixa == "estornado" &&
               await Estado("hotel", "V7") == "livre", "dívida escondida");
    }
}
