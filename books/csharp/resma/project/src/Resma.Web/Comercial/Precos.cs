public record Produto(string Codigo, string Nome, string Unidade, int Conteudo,
    int? Gramas, int Preco, int Saldo);
public record Parcela(int Numero, Produto Produto, Linha Linha);
public record Conta(int Versao, Parcela[] Parcelas, int Total);

public static class Precos
{
    public static readonly DateTimeOffset Troca = new(2027, 3, 10, 11, 50, 0, TimeSpan.FromHours(-3));

    public static Produto[] Lista(string empresa, string comprador, int versao)
    {
        if (empresa == "Maré" && comprador == "Sol")
            return [new("P75-R", "Papel A4 Maré", "resma", 1, 75, 4700, 6)];
        if (empresa != "Aurora" || comprador is not ("Ipê" or "Cedro")) return [];
        var preco = comprador == "Cedro" ? 3200 : versao == 1 ? 3000 : 3100;
        return [
            new("P75-R", "Papel A4 75 g", "resma", 1, 75, preco, 15),
            new("P75-C", "Papel A4 75 g", "caixa", 10, 75, 30000, 4),
            new("P90-R", "Papel A4 90 g", "resma", 1, 90, 3900, 5),
            new("AZ-C", "Caneta azul", "caixa", 12, null, 2400, 8)
        ];
    }

    public static int Versao(DateTimeOffset agora) => agora < Troca ? 1 : 2;

    public static Conta? Cotar(string empresa, Pedido p, int versao)
    {
        if (p.Itens is not { Length: >= 1 and <= 10 }) return null;
        var lista = Lista(empresa, p.Comprador, versao);
        var partes = new List<Parcela>();
        int total = 0;
        foreach (var i in p.Itens)
        {
            if (i is null || i.Quantidade is < 1 or > 999 || i.Numero <= 0 ||
                partes.Any(x => x.Numero == i.Numero)) return null;
            var produto = lista.SingleOrDefault(x => x.Codigo == i.Codigo);
            if (produto == null) return null;
            var linha = new Linha(i.Quantidade, produto.Conteudo, produto.Preco);
            total = checked(total + linha.Total);
            partes.Add(new(i.Numero, produto, linha));
        }
        return new(versao, partes.ToArray(), total);
    }
}
