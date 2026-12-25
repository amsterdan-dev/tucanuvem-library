# 13. O preço que vale para esta escola

Uma resma tem código P75-R. A escola paga R$ 30 e a clínica R$ 32. Clara muda o comprador depois de digitar três resmas. Se o total continuar em R$ 90, qual chave deve ter faltado no cálculo?

## Separar quem vende de quem compra

Use `Aurora` para a empresa da sessão. Use `Ipê`, `Cedro` e `Sol` como códigos dos compradores Escola Ipê, Clínica Cedro e Loja Sol. O código depois do hífen identifica a embalagem. Na bancada o catálogo é pequeno e fixo. Uma troca de tabela pode ser representada pelo instante que lhe dá vigência. Vamos começar com um relógio no papel.

**Arquivo `src/Resma.Web/Comercial/Precos.cs`**

```csharp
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
```

Leia de fora para dentro. A lista escolhe apenas produtos do contrato. A parcela associa o número da linha à embalagem. Um item desconhecido invalida o cálculo completo. Devolver só o subtotal das linhas encontradas pareceria um desconto. A conta não movimenta o saldo.

**Arquivo `tests/Resma.Tests/Contratos.cs`**

```csharp
public class Contratos
{
    [Theory]
    [InlineData("Aurora", "Ipê", 9000)]
    [InlineData("Aurora", "Cedro", 9600)]
    [InlineData("Maré", "Sol", 14100)]
    [InlineData("Maré", "Ipê", null)]
    public void MesmoCodigo(string empresa, string comprador, int? total)
    {
        var p = new Pedido(comprador, ["3 resmas"], [new(1, "P75-R", 3)]);
        Assert.Equal(total, Precos.Cotar(empresa, p, 1)?.Total);
    }

    [Fact]
    public void Vigencia()
    {
        Assert.Equal(1, Precos.Versao(Precos.Troca.AddTicks(-1)));
        Assert.Equal(2, Precos.Versao(Precos.Troca));
    }
}
```

Rode `./m testar`. Force temporariamente `"Ipê"` no lugar de `p.Comprador` em `Cotar`. Qual teste cai mesmo quando o código de papel continua válido? Restaure a consulta e experimente trocar `<` por `<=` na vigência. Um único instante fica do lado errado da fronteira. Restaure `<` e execute `./m testar` antes de avançar.

**Leve para outra loja.** Uma caixa de dez na segunda tabela ainda custa R$ 300. Qual seria o total errôneo se você a desmontasse em avulsas para descobrir o preço?

**Conferência.** Dez vezes R$ 31 dão R$ 310. Uma caixa não consome dez unidades do saldo avulso. Também não há oferta de P90-C. Falta de oferta precisa de nova negociação, enquanto preço zero seria uma oferta gratuita explícita. Agora estamos prontos para misturar duas embalagens no mesmo pedido.

[Sumário](Sum%C3%A1rio.md) · [Papel e canetas na mesma frase](14%20-%20Papel%20e%20canetas%20na%20mesma%20frase.md)
