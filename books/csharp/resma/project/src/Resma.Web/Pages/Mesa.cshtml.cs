using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

public class MesaModel(ResmaDb db, Sessao sessao, Relogio tempo) : PageModel
{
    public string Empresa => sessao.Empresa;
    public string Contexto => sessao.Contexto;
    public string Nome => sessao.Pessoa.UserName!;
    public bool PodeCriar => sessao.Pessoa.Vende;
    public bool Vende => PodeCriar && F?.Aprovada != true && Response.StatusCode is 200 or 422;
    public Recibo? Comprovante { get; set; }
    public Retrato? Fixado { get; set; }
    public Ficha? F { get; set; }
    public Pedido P { get; set; } = null!;
    public int Numero { get; set; }
    public int Proximo { get; set; }
    public Ficha[] Recentes { get; set; } = [];
    public Pedido? Rascunho { get; set; }
    public string? EntradaInvalida { get; set; }
    public string? Erro { get; set; }
    public DateTimeOffset Agora { get; } = tempo.Agora;
    public Conta? Conta => Fixado?.Conta ?? Precos.Cotar(Empresa, P, Precos.Versao(Agora));
    public Previsao? Estimativa => Fixado == null ?
        Prazo.Calcular(Empresa, P.Bairro, Agora) : Fixado.Prazo;

    static bool NumeroValido(Microsoft.Extensions.Primitives.StringValues valores, out int id)
    {
        id = 0;
        return valores.Count == 1 && int.TryParse(valores[0], System.Globalization.NumberStyles.None,
            System.Globalization.CultureInfo.InvariantCulture, out id) && id > 0;
    }

    public async Task OnGetAsync()
    {
        int id = 7;
        if (Request.Query.TryGetValue("id", out var valores) && !NumeroValido(valores, out id))
        {
            Response.StatusCode = 400;
            return;
        }
        await Carregar(id);
    }

    async Task Carregar(int id)
    {
        Numero = id;
        var minhas = db.Fichas.AsNoTracking().Where(f => f.Empresa == Empresa);
        Recentes = await minhas.OrderByDescending(f => f.Alterada).ThenByDescending(f => f.Id)
            .Take(30).ToArrayAsync();
        var maior = await minhas.MaxAsync(f => (int?)f.Id) ?? 0;
        if (maior < int.MaxValue) Proximo = maior + 1;
        else
        {
            long livre = 1;
            await foreach (var n in minhas.OrderBy(f => f.Id).Select(f => f.Id).AsAsyncEnumerable())
            {
                if (n < livre) continue;
                if (n != livre) break;
                livre++;
            }
            Proximo = livre > int.MaxValue ? 0 : (int)livre;
        }
        F = await minhas.SingleOrDefaultAsync(f => f.Id == Numero);
        if (F?.Aprovada == true)
        {
            Comprovante = await db.Set<Recibo>().SingleAsync(r => r.Empresa == Empresa && r.Ficha == Numero);
            var doc = await db.Set<Documento>().SingleAsync(d =>
                d.Empresa == Empresa && d.Ficha == Numero && d.Id == Comprovante.Documento);
            Fixado = System.Text.Json.JsonSerializer.Deserialize<Retrato>(doc.Corpo)
                ?? throw new InvalidDataException("Retrato ausente");
        }
        P = F?.Ler() ?? new(Empresa == "Aurora" ? "Ipê" : "Sol", [], []);
    }

    public async Task<IActionResult> OnPostAsync(int id, int revisao, string comprador,
        string? texto, string? bairro, bool completo, string?[] codigo, int[] quantidade)
    {
        if (!NumeroValido(Request.Form["id"], out var numero) || numero != id)
        {
            Response.StatusCode = 400;
            return Page();
        }
        if (!ModelState.IsValid || codigo.Length != 10 || quantidade.Length != 10)
        {
            await Carregar(id);
            Erro = "Confira os dados enviados. Copie a tentativa antes de reabrir a ficha.";
            EntradaInvalida = string.Join("\n", new[] { comprador, bairro, completo ? "Conferido" : "Sem conferência", texto }
                .Concat(Request.Form["codigo"].Select((c, i) =>
                     $"Linha {i+1} · {c} × {Request.Form["quantidade"].ElementAtOrDefault(i)}")));
            Response.StatusCode = 400;
            return Page();
        }
        var itens = Enumerable.Range(0, 10).Where(i => !string.IsNullOrEmpty(codigo[i]))
            .Select(i => new Item(i+1, codigo[i]!, quantidade[i])).ToArray();
        var p = new Pedido(comprador, (texto ?? "").Replace("\r", "").Trim().Split('\n'), itens, bairro, completo);
        var status = await Edicao.Salvar(db, sessao, id, p, revisao == 0 ? null : revisao);
        if (status is 200 or 201) return Redirect("/mesa?id=" + id);
        await Carregar(id);
        if (status == 422 && (F?.Aprovada == true || (F?.Revisao ?? 0) != revisao))
            status = revisao == 0 || F?.Aprovada == true ? 409 : 412;
        Response.StatusCode = status;
        Erro = status != 422 ?
            "Outra pessoa alterou este orçamento. Compare sua edição com a versão salva antes de continuar." :
            string.IsNullOrWhiteSpace(texto) ? "Informe a mensagem do cliente." :
            p.Mensagens.Any(string.IsNullOrWhiteSpace) ? "Remova as linhas em branco entre as mensagens." :
            p.Mensagens.Length > 50 ? "Use no máximo 50 mensagens, uma por linha." :
            "Confira os produtos, as quantidades e o bairro.";
        if (status == 422) P = p;
        else Rascunho = p;
        return Page();
    }
}
