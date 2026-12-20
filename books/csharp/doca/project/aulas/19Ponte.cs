public record Saida(string Id,string Carga,string Tipo,DateTimeOffset Instante);

public sealed class Ponte() : Etapa(19, "aceito", "incompatível")
{
    public static Saida? Ler(string json)
    {
        var msg = JsonSerializer.Deserialize<Saida>(json,JsonSerializerOptions.Web);
        return msg is { Tipo:"saida.v1", Instante:var t } && t != default
            && !string.IsNullOrWhiteSpace(msg.Carga) && !string.IsNullOrWhiteSpace(msg.Id) ? msg : null;
    }
    public static async Task Sair(Banco db,int hora,string carga)
    {
        Mesa.Exigir(await Reenvio.Reservar(db,new Pedido(hora,carga,"Mar")) == 201,"reserva");
        Mesa.Exigir(await Portaria.Mover(db,new Movimento(carga,1,"patio")) == 204,"entrada");
        Mesa.Exigir(await Portaria.Mover(db,new Movimento(carga,2,"saiu")) == 204,"saída");
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db = mesa.Db;
        await Sair(db,18,"TR18");
        var corpo = await mesa.Http.GetStringAsync("/eventos/TR18:3");
        var dado = Ler(risco ? corpo.Replace("saida.v1","saida.v2") : corpo);
        return dado?.Carga == "TR18" ? "aceito" : "incompatível";
    }
}
