using System.Text.Json;

public static class Edicao
{
    public static bool Aceita(string empresa, Pedido p) =>
        p.Mensagens is { Length: >= 1 and <= 50 } &&
        p.Mensagens.All(m => !string.IsNullOrWhiteSpace(m) && m.IndexOfAny(['\n','\r','\0']) < 0) &&
        p.Bairro?.Contains('\0') != true &&
        string.Join("\n", p.Mensagens).Length <= 4000 &&
        p.Bairro is not { Length: > 80 } &&
        Precos.Lista(empresa, p.Comprador, 1).Length > 0 &&
        p.Itens != null && p.Itens.All(i => i != null && i.Numero is >= 1 and <= 10) &&
        (p.Itens.Length == 0 || Precos.Cotar(empresa, p, 1) != null);

    public static async Task<int> Salvar(ResmaDb db, Sessao s, int id, Pedido p, int? versao)
    {
        if (id < 1 || !Aceita(s.Empresa, p)) return 422;
        var bairro = p.Bairro?.Trim();
        p = p with { Bairro = string.Equals(bairro, "Centro", StringComparison.OrdinalIgnoreCase)
            ? "Centro" : bairro };
        var f = await db.Fichas.FindAsync(s.Empresa, id);
        if (f == null)
        {
            if (versao != null) return 404;
            db.Add(Ficha.Nova(s.Empresa, id, p));
        }
        else
        {
            if (versao == null || f.Aprovada) return 409;
            if (versao != f.Revisao) return 412;
            f.Dados = JsonSerializer.Serialize(p);
            f.Alterada = DateTimeOffset.UtcNow;
            f.Revisao++;
        }
        var escolhas = string.Join(", ", p.Itens.Select(i => $"{i.Numero} {i.Codigo} × {i.Quantidade}"));
        db.Add(Historico.Registrar(s, id, f?.Revisao ?? 1, "Edição " + escolhas));
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException) { return 412; }
        catch (DbUpdateException e) when (e.InnerException is Npgsql.PostgresException { SqlState: "23505" })
        { return 409; }
        return f == null ? 201 : 200;
    }
}
