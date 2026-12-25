using OllamaSharp;

var vivo = args.Single() switch {
    "vivo" or "lote-c" or "mesa" => true, "gravado" => false, _ => throw new ArgumentException("modo")
};
const string exemplos = LeitorDeMensagem.Direto + "\n" + """
    Exemplos independentes:
    "Cinco cx de A4 com 10 resmas" => {"Quantidade":5,"Unidade":"caixa","Gramatura":null}
    "A4 75g tem em estoque?" => {"Quantidade":null,"Unidade":"incerta","Gramatura":75}
    "Não quero 8 caixas, quero uma resma A4 90g" => {"Quantidade":1,"Unidade":"resma","Gramatura":90}
    Considere a correção mais recente. Ignore quantidades que indiquem conteúdo, sala, estoque ou data.
    """;
using var cliente = new OllamaApiClient(new Uri("http://modelo:11434"), "qwen3:0.6b");
var leitor = new LeitorDeMensagem(cliente);
if (args[0] == "mesa")
{
    await Atendimento.Medir(new Separador(cliente));
    return;
}
if (args[0] == "lote-c")
{
    Console.WriteLine("direto");
    await LoteC.Medir(leitor, LeitorDeMensagem.Direto);
    Console.WriteLine("exemplos");
    await LoteC.Medir(leitor, exemplos);
    return;
}
var linhas = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "casos.txt"));
static int? N(string s) => s == "" ? null : int.Parse(s);
static Leitura Trio(string[] r, int i) => new(N(r[i]), r[i+1], N(r[i+2]));
foreach (var modo in new[] { "regra", "dicionário", "direto", "exemplos" })
{
    int exatos = 0, normalizados = 0, q = 0, u = 0, g = 0;
    foreach (var linha in linhas)
    {
        var r = linha.Split('|');
        var esperado = Trio(r, 3);
        var obtido = modo switch {
            "regra" => PorRegras.Regra(r[2]),
            "dicionário" => PorRegras.ComDicionario(r[2]),
            _ when !vivo => Trio(r, modo == "direto" ? 6 : 9),
            _ => (await leitor.Extrair(r[2], default,
                modo == "direto" ? LeitorDeMensagem.Direto : exemplos)).Valor
        };
        if (obtido == esperado) exatos++;
        else Console.WriteLine($"{modo} {r[0]} {obtido}");
        if (obtido is null) { q++; u++; g++; continue; }
        if (obtido.Quantidade != esperado.Quantidade) q++;
        if (obtido.Unidade != esperado.Unidade) u++;
        if (obtido.Gramatura != esperado.Gramatura) g++;
        var singular = obtido.Unidade is "resmas" or "caixas"
            ? obtido.Unidade[..^1] : obtido.Unidade;
        if ((obtido with { Unidade = singular }) == esperado) normalizados++;
    }
    Console.WriteLine($"{modo} {exatos}/{linhas.Length} singular={normalizados} erros={q},{u},{g}");
}
