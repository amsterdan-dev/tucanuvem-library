public record Leitura(string Id,string Carga,DateTimeOffset Instante,string Ponto,int Decimos);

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
