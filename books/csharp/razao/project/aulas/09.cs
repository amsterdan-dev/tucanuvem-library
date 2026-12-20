static partial class Razao
{
    public static async Task Aula09(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Diario(db);
        if (await Pagar("entrada", 1000) != Saida.Conflito || await SaldoVale(db) != 1000)
            throw new Exception("a carga foi confundida com uma compra");
        var dupla = new Encontro();
        var r = await Task.WhenAll(Pagar("venda-18",400,dupla),
            Pagar(erro ? "nova-18" : "venda-18",400,dupla));
        var trocado = await Pagar("venda-18", 399);
        long saldo = await SaldoVale(db);
        Console.WriteLine($"{r[0]} {r[1]} outro valor={trocado} saldo={saldo}");
        Exigir(r.Contains(Saida.Confirmada) && r.Contains(Saida.Repetida)
            && trocado == Saida.Conflito && saldo == 600, "reconhecer a mesma intenção");
    }
}
