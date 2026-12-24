static partial class Viagem
{
    record Oferta(bool Quarto, bool Lugar, bool Pagamento);
    static string Avaliar(Oferta o, bool erro = false) =>
        o.Quarto && (erro || o.Lugar) && o.Pagamento ? "confirmada" : "pendente";

    public static Task Aula01(bool erro, string[] args)
    {
        var incompleta = Avaliar(new(true, false, true), erro);
        Console.WriteLine($"sem poltrona={incompleta}");
        if ((erro && incompleta != "confirmada") || Avaliar(new(true,true,true)) != "confirmada" ||
            Avaliar(new(false,true,true)) != "pendente" || Avaliar(new(true,true,false)) != "pendente")
            throw new Exception("controle da oferta");
        Exigir(incompleta == "pendente", "promessa sem assento");
        return Task.CompletedTask;
    }
}
