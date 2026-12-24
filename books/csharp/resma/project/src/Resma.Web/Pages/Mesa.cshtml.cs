using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

public class MesaModel(ResmaDb db, Sessao sessao, Relogio tempo) : PageModel
{
    public string Empresa => sessao.Empresa;
    public bool Vende => sessao.Pessoa.Vende && F?.Aprovada != true;
    public Recibo? Comprovante { get; set; }
    public Retrato? Fixado { get; set; }
    public Ficha? F { get; set; }
    public Pedido P { get; set; } = null!;
    public int Numero { get; set; }
    public DateTimeOffset Agora { get; } = tempo.Agora;
    public Conta? Conta => Fixado?.Conta ?? Precos.Cotar(Empresa, P, Precos.Versao(Agora));
    public Previsao? Estimativa => Fixado == null ?
        Prazo.Calcular(Empresa, P.Bairro, Agora) : Fixado.Prazo;
    public async Task OnGetAsync(int id = 7)
    {
        Numero = id;
        F = await db.Fichas.FindAsync(Empresa, id);
        if (F?.Aprovada == true)
        {
            Comprovante = await db.Set<Recibo>().SingleAsync(r => r.Empresa == Empresa && r.Ficha == id);
            var doc = await db.Set<Documento>().SingleAsync(d =>
                d.Empresa == Empresa && d.Ficha == id && d.Id == Comprovante.Documento);
            Fixado = System.Text.Json.JsonSerializer.Deserialize<Retrato>(doc.Corpo)
                ?? throw new InvalidDataException("Retrato ausente");
        }
        P = F?.Ler() ?? new(Empresa == "Aurora" ? "Ipê" : "Sol", [], []);
    }

    public async Task<IActionResult> OnPostAsync(int id, int revisao, string comprador,
        string texto, string? bairro, bool completo, string?[] codigo, int[] quantidade)
    {
        if (!ModelState.IsValid || codigo.Length != 10 || quantidade.Length != 10)
            return BadRequest("Revise as dez posições.");
        var itens = Enumerable.Range(0, 10).Where(i => !string.IsNullOrEmpty(codigo[i]))
            .Select(i => new Item(i+1, codigo[i]!, quantidade[i])).ToArray();
        var p = new Pedido(comprador, texto.Replace("\r", "").Trim().Split('\n'), itens, bairro, completo);
        var status = await Edicao.Salvar(db, sessao, id, p, revisao == 0 ? null : revisao);
        return status is 200 or 201 ? Redirect("/mesa?id=" + id) :
            StatusCode(status, "Não salvei. Volte e compare com a versão atual em outra aba.");
    }
}
