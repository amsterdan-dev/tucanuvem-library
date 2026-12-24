using System.Text.Json;

public record Linha(int Versao, Guid Operacao, string Tipo, int Formato, string Dados)
{
    private record Antiga(int assento);
    private record Corpo(int lugar, Guid? cancelada);
    private static readonly JsonSerializerOptions Regras = new()
    {
        RespectRequiredConstructorParameters = true
    };

    public static Linha Gravar(Fato f)
    {
        string tipo = f.Cancelada is null ? "reservada" : "liberada";
        var dados = JsonSerializer.Serialize(new Corpo(f.Lugar, f.Cancelada));
        return new(f.Versao, f.Operacao, tipo, 2, dados);
    }

    public Fato Ler()
    {
        if (Operacao == Guid.Empty) throw new InvalidDataException("Operação ausente");
        var corpo = Formato switch
        {
            1 when Tipo == "reservada" =>
                new Corpo(Decodificar<Antiga>().assento, null),
            2 => Decodificar<Corpo>(),
            _ => throw new InvalidDataException("Formato desconhecido")
        };
        if (corpo.lugar is < 1 or > 4 || corpo.cancelada == Guid.Empty ||
            Tipo != (corpo.cancelada is null ? "reservada" : "liberada"))
            throw new InvalidDataException("Corpo incompatível");
        return new(Versao, Operacao, corpo.lugar, corpo.cancelada);
    }

    private T Decodificar<T>() where T : class
        => JsonSerializer.Deserialize<T>(Dados, Regras)
            ?? throw new InvalidDataException("Corpo ausente");
}
