static partial class Condominio
{
    record Ficha(string Empresa, int Numero, string Servico);
    static readonly Ficha[] Iniciais = [
        new("ipe", 7, "Pintura"), new("mare", 7, "Revisão")
    ];

    public static Task Aula01(bool erro, string[] args)
    {
        Ficha? Obter(string empresa, int numero) =>
            Iniciais.FirstOrDefault(f => f.Numero == numero && (erro || f.Empresa == empresa));
        var a = Obter("ipe", 7);
        var b = Obter("mare", 7);
        Console.WriteLine($"Ipê={a?.Servico} Maré={b?.Servico}");
        if (erro && (a != Iniciais[0] || b != a || Obter("ipe", 8) is not null))
            throw new Exception("controle do número sem empresa");
        Exigir(a == new Ficha("ipe", 7, "Pintura") && b == new Ficha("mare", 7, "Revisão")
               && Obter("ipe", 8) is null, "ficha da vizinha");
        return Task.CompletedTask;
    }
}
