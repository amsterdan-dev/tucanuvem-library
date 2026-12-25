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
        if (f.Aprovada) return Results.Conflict();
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
