static partial class Razao
{
    sealed class RespostaPerdida() : IOException("cliente saiu antes de ler");

    static async Task<Saida> Recuperar(string chave, long valor, bool trocar)
    {
        try
        {
            var saida = await Pagar(chave, valor);
            Exigir(saida == Saida.Confirmada, "preparar perda de resposta");
            throw new RespostaPerdida();
        }
        catch (RespostaPerdida)
        {
            return await Pagar(trocar ? chave + "-outra" : chave, valor);
        }
    }

    public static async Task Aula10(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Diario(db);
        var reconhecida = await Recuperar("lanche", 700, false);
        var alterada = await Pagar("lanche", 701);
        var distinta = await Pagar("outro", 700);
        Exigir(reconhecida == Saida.Repetida && alterada == Saida.Conflito &&
            distinta == Saida.SemSaldo && await SaldoVale(db) == 300 && await Orfaos(db) == 0 &&
            (long)(await Valor(db, "select count(*) from movimento where debito=2"))! == 1,
            "procurar a compra antes de consultar o saldo");
        Console.WriteLine("lanche repetido, troca em conflito, outra compra sem saldo");

        await Diario(db);
        var r = await Recuperar("sopa", 300, erro);
        var linhas = (long)(await Valor(db, "select count(*) from movimento where debito=2"))!;
        Console.WriteLine($"resposta={r} compras={linhas} saldo={await SaldoVale(db)}");
        Exigir(r == Saida.Repetida && linhas == 1 && await SaldoVale(db) == 700,
            "repetir depois da confirmação perdida");
    }
}
