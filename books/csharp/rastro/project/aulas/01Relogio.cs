using System.Text.Json.Serialization;

public sealed class RelogioJson : JsonConverter<DateTimeOffset>
{
    public override DateTimeOffset Read(ref Utf8JsonReader reader, Type tipo, JsonSerializerOptions opcoes)
    {
        if (reader.TokenType!=JsonTokenType.String || !reader.TryGetDateTimeOffset(out var valor))
            throw new JsonException("instante inválido");
        var texto=reader.GetString()!;
        var zona=texto.EndsWith('Z') ? 1 :
            texto.Length>=6 && (texto[^6] is '+' or '-') && texto[^3]==':' ? 6 : 0;
        if (zona==0 || !texto.Contains('T')) throw new JsonException("falta o deslocamento");
        var ponto=texto.IndexOf('.');
        if (ponto>=0 && texto.Length-zona-ponto-1>6)
            throw new JsonException("use até seis casas de segundo");
        return valor;
    }

    public override void Write(Utf8JsonWriter writer, DateTimeOffset valor, JsonSerializerOptions opcoes) =>
        writer.WriteStringValue(valor);
}

public record Leitura(string Id,string Carga,
    [property: JsonConverter(typeof(RelogioJson))] DateTimeOffset Instante,string Ponto,
    [property: JsonRequired] int Decimos);

public sealed class Relogio() : Etapa(1, "estrada", "fila")
{
    public static Leitura Marco(string id,string carga,int minuto,string ponto,int decimos=45) =>
        new(id,carga,new DateTimeOffset(2026,12,20,0,0,0,TimeSpan.Zero)
            .AddMinutes(minuto),ponto,decimos);

    public override Task<string> Medir(Mesa mesa, bool risco)
    {
        var pacote = new[] { Marco("a","R1",840,"patio"),
            Marco("b","R1",900,"estrada"), Marco("c","R1",810,"fila") };
        var ultima = risco ? pacote.Last() : pacote.MaxBy(m => m.Instante)!;
        return Task.FromResult(ultima.Ponto);
    }
}
