static partial class Viagem
{
    record Oferta(bool Quarto, bool Lugar, bool Pagamento);
    static string Avaliar(Oferta o, bool erro = false) =>
        o.Quarto && (erro || o.Lugar) && o.Pagamento ? "confirmada" : "pendente";

    public static Task Aula01(bool erro, string[] args)
    {
        var incompleta = Avaliar(new(true, false, true), erro);
        Console.WriteLine($"sem poltrona={incompleta}");
        Exigir(incompleta == "pendente" && Avaliar(new(true, true, true)) == "confirmada"
            && Avaliar(new(false, true, true)) == "pendente"
            && Avaliar(new(true, true, false)) == "pendente", "promessa sem assento");
        return Task.CompletedTask;
    }
}
