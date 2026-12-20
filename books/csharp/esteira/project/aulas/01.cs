static partial class Esteira
{
    internal readonly record struct Oferta(int Numero, int Centavos, int Saldo)
    {
        public bool Valida => Centavos > 0 && Saldo >= 0;
    }

    static Oferta Separar(string linha)
    {
        var campos = linha.Split(';');
        if (campos.Length != 3) throw new FormatException("três campos");
        return new(int.Parse(campos[0]), int.Parse(campos[1]), int.Parse(campos[2]));
    }

    public static Task Aula01(bool erro, string[] args)
    {
        string[] lista = ["1;790;6", "2;-1;3", "3;250;0"];
        if (Separar("1;0;6").Valida) throw new Exception("preço zero");
        if (Separar("1;790;-1").Valida) throw new Exception("saldo negativo");
        if (!Separar("1;1;0").Valida) throw new Exception("um centavo sem estoque");
        int aceitas = 0, rejeitadas = 0;
        foreach (var linha in lista)
        {
            if (Separar(linha).Valida) aceitas++;
            else if (!erro) rejeitadas++;
        }
        Console.WriteLine($"lidas={lista.Length} aceitas={aceitas} rejeitadas={rejeitadas}");
        Exigir(aceitas == 2 && rejeitadas == 1, "recibo incompleto");
        return Task.CompletedTask;
    }
}
