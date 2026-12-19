static partial class Razao
{
    const int Caixa = 1, Vale = 2, Barraca = 3;
    record Partida(int Debito, int Credito, long Valor);
    static long Liquido(Partida p, int conta) =>
        (p.Debito == conta ? p.Valor : 0) - (p.Credito == conta ? p.Valor : 0);

    public static Task Aula04(bool erro, string[] args)
    {
        var entrada = new Partida(Caixa, Vale, 1000);
        var gasto = erro ? new Partida(Barraca, Vale, 700) : new Partida(Vale, Barraca, 700);
        long Saldo(int c) => Liquido(entrada, c) + Liquido(gasto, c);
        Console.WriteLine($"caixa={Saldo(Caixa)} vale={Saldo(Vale)} barraca={Saldo(Barraca)}");
        Exigir(Saldo(Caixa) + Saldo(Vale) + Saldo(Barraca) == 0, "desequilíbrio");
        Exigir(Saldo(Vale) == -300 && Saldo(Barraca) == -700, "respeitar o sentido da compra");
        return Task.CompletedTask;
    }
}
