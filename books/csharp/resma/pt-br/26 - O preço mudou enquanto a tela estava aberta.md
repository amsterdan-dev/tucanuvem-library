# 26. O preço mudou enquanto a tela estava aberta

Às 11h49 Clara conferiu a ficha. Às 11h50 a tabela da escola virou. A conversa não mudou uma letra. A etiqueta da revisão ainda é a mesma. Quanto mudou no total? Faça a conta do acréscimo primeiro, sem recalcular as canetas.

## Duas revisões diferentes

A revisão de edição protege a conversa. A comercial conserva o comprador, as linhas precificadas e a condição de entrega que Clara viu. O instante da leitura fica fora do conteúdo comparável. Se ele entrasse na igualdade, toda confirmação um segundo depois pareceria obsoleta. O dia de entrada e a fonte da previsão precisam ficar dentro.

Imagine que Clara conferiu uma resma, salvou duas e depois três. Cada gravação gerou uma revisão de edição. Ela pediu uma foto depois de cada uma, com o relógio de estudo parado. Se ordenar as fotos só pela hora, qual delas o banco devolve? Um empate deixa a escolha em aberto. Defina a base da comparação como a maior revisão de edição já fotografada e, dentro dela, o instante mais recente. Para a mesma revisão e o mesmo instante, a tabela e a regra são as mesmas. É o total anterior que nos interessa.

**Arquivo `src/Resma.Web/Comercial/Revisar.cs`**

```csharp
using System.Text.Json;
public record Retrato(string Comprador, Conta Conta, Previsao? Prazo, string? Bairro);
public record Documento(Guid Id, string Empresa, int Ficha, int Revisao, string Autor,
    DateTimeOffset Em, string Corpo);

public static class Revisar
{
    public static Retrato? Montar(Ficha f, DateTimeOffset agora)
    {
        var p = f.Ler();
        if (!p.Completo || string.IsNullOrWhiteSpace(p.Bairro)) return null;
        var conta = Precos.Cotar(f.Empresa, p, Precos.Versao(agora));
        if (conta == null || conta.Parcelas.GroupBy(x => x.Produto.Codigo)
            .Any(g => g.Sum(x => x.Linha.Quantidade) > g.First().Produto.Saldo)) return null;
        var prazo = Prazo.Calcular(f.Empresa, p.Bairro, agora);
        if (prazo == null && !(f.Empresa == "Maré" && p.Bairro == "Centro")) return null;
        return new(p.Comprador, conta, prazo, p.Bairro);
    }

    public static async Task<IResult> Criar(int id, int revisao, ResmaDb db, Sessao s, Relogio tempo)
    {
        var f = await db.Fichas.FindAsync(s.Empresa, id);
        if (f == null) return Results.NotFound();
        if (f.Revisao != revisao) return Results.StatusCode(412);
        var agora = tempo.Agora;
        var foto = Montar(f, agora);
        if (foto == null)
        {
            var pedido = f.Ler();
            var conta = Precos.Cotar(s.Empresa, pedido, Precos.Versao(agora));
            if (conta != null)
                foreach (var grupo in conta.Parcelas.GroupBy(x => x.Produto.Codigo))
                {
                    var qtd = grupo.Sum(x => x.Linha.Quantidade);
                    var saldo = grupo.First().Produto.Saldo;
                    if (qtd > saldo)
                        return Results.UnprocessableEntity($"{grupo.Key} · pedido {qtd} · saldo {saldo}.");
                }
            return Results.UnprocessableEntity("Confira os itens e o bairro (Centro). Marque a conferência e salve.");
        }
        var anterior = await db.Set<Documento>().Where(d => d.Empresa == s.Empresa && d.Ficha == id)
            .OrderByDescending(d => d.Revisao).ThenByDescending(d => d.Em).FirstOrDefaultAsync();
        var antes = anterior == null ? (int?)null :
            JsonSerializer.Deserialize<Retrato>(anterior.Corpo)!.Conta.Total;
        var doc = new Documento(Guid.NewGuid(), s.Empresa, id, f.Revisao, s.Pessoa.Id,
            agora.ToUniversalTime(), JsonSerializer.Serialize(foto));
        db.Add(doc);
        await db.SaveChangesAsync();
        return Results.Ok(new { doc.Id, doc.Revisao, chave = Guid.NewGuid(), foto, antes, diferenca = foto.Conta.Total - antes });
    }
}
```

Dois detalhes passam despercebidos com uma linha. Em caso de excesso, o aviso identifica código, pedido somado e saldo. Agrupar por código impede que duas linhas de dez avulsas passem por um saldo de quinze. E a diferença só existe quando há retrato anterior. Mostre a ausência explicitamente. A Maré permite apenas retirada no Centro.

**Em `src/Resma.Web/Dados/ResmaDb.cs`, substitua**

```csharp
        b.Entity<Ativa>().HasKey(a => a.Empresa);
```

**Por**

```csharp
        b.Entity<Ativa>().HasKey(a => a.Empresa);
        b.Entity<Documento>().HasKey(d => d.Id);
        b.Entity<Documento>().HasOne<Ficha>().WithMany()
            .HasForeignKey(d => new { d.Empresa, d.Ficha });
```

**Em `src/Resma.Web/Dados/Api.cs`, substitua**

```csharp
        app.MapPost("/orcamentos", async (ResmaDb db, Sessao s, Pedido p, int numero) =>
```

**Por**

```csharp
        app.MapPost("/orcamentos/{id:int}/revisoes", Revisar.Criar);
        app.MapPost("/orcamentos", async (ResmaDb db, Sessao s, Pedido p, int numero) =>
```

**Arquivo `tests/Resma.Tests/Retratos.cs`**

```csharp
public class Retratos
{
    [Fact]
    public void SoMudouATabela()
    {
        var f = Ficha.Nova("Aurora", 7, new("Ipê", ["Papel e canetas"],
            [new(1,"P75-R",3), new(2,"AZ-C",2)], "Centro", true));
        Assert.Equal(13800, Revisar.Montar(f, Precos.Troca.AddMinutes(-1))?.Conta.Total);
        Assert.Equal(14100, Revisar.Montar(f, Precos.Troca)?.Conta.Total);
        Assert.Equal(1, f.Revisao);
    }

    [Theory]
    [InlineData(5, true)]
    [InlineData(10, false)]
    public void SaldoSomado(int mais, bool cabe)
    {
        var f = Ficha.Nova("Aurora", 8, new("Ipê", ["Papel"],
            [new(1,"P75-R",10),new(2,"P75-R",mais)], "Centro", true));
        Assert.Equal(cabe, Revisar.Montar(f, Precos.Troca) != null);
    }
}
```

Rode `./m dotnet restore src/Resma.Web` antes de `./m dotnet ef migrations add Retratos --project src/Resma.Web`, inspecione `./m dotnet ef migrations script Geracoes Retratos --project src/Resma.Web` e faça `./m migrar` e `./m testar`. Inicie `./m web` em A. Com Clara na mesa, retome a ficha 7 da Aurora. Se experimentou outros dados, volte a Ipê, Centro, três unidades de P75-R e duas de AZ-C. Marque a conferência, salve e confirme que a página reaberta conservou a marca. Rode no console `await (await api(raiz+"/revisoes?revisao="+versao,"POST")).json()`. Procure 13800. Desmarque e salve outra vez. Abra a aba **Rede** do navegador e repita a operação no console. Espere 422 na requisição de revisão. O método `json()` mostra a mensagem de recusa que veio no corpo. O código HTTP aparece na aba **Rede**. Volte a confirmar e salve.

**Confira sua previsão.** Em outra ficha livre da Aurora, registre Ipê, Centro e uma linha P75-R. Na conversa escreva “Confirmo uma resma de A4 75 g para o Centro”. Faça três gravações com o relógio parado, primeiro uma resma, depois duas e por fim três. Em cada mudança acrescente a confirmação da nova quantidade à conversa, corrija a linha e marque a conferência novamente. Após cada gravação, execute a mesma chamada de revisão na página reaberta. Espere 3000, 6000 e 9000 centavos. Procure `antes` e `diferenca` no último resultado. Devem ser 6000 e 3000. Se aparecerem 3000 e 6000, confira a ordenação antes de trocar a tabela de preços. Volte à ficha 7.

**Duas propostas de R$ 300 são iguais?** Dez avulsas da tabela inicial e uma caixa têm o mesmo total. Trocar a apresentação afeta embalagem e saldo. Comparar apenas centavos aceitaria a mudança silenciosa. A próxima operação vai conferir o corpo inteiro e a revisão de edição no momento da decisão.

[Sumário](Sum%C3%A1rio.md) · [Um clique com consequências](27%20-%20Um%20clique%20com%20consequ%C3%AAncias.md)
