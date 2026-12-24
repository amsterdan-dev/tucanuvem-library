using System.Security.Cryptography;
using System.Text;

public record Fonte(string Empresa, string Id, DateOnly Inicio, DateOnly? Fim,
    string Secao, string Texto, string Resumo);

public static class Importador
{
    static readonly DateOnly Virada = new(2027, 3, 1);
    public static Fonte[] Ler()
    {
        var fontes = new Dictionary<string,Fonte>();
        void Incluir(string empresa, string id, DateOnly inicio, DateOnly? fim)
        {
            using var leitor = new StreamReader(typeof(Importador).Assembly
                .GetManifestResourceStream($"Resma.Web.Politicas.{id}.md")!);
            var partes = leitor.ReadToEnd().Replace("\r", "").Trim().Split('\n', 2);
            if (partes.Length != 2 || !partes[0].StartsWith("## ") || partes[1].Length > 800)
                throw new InvalidDataException(id);
            var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(partes[1])));
            fontes.Add(id, new(empresa, id, inicio, fim, partes[0][3..], partes[1], hash));
        }
        Incluir("Aurora", "aurora1", new(2026,1,1), Virada);
        Incluir("Aurora", "aurora2", Virada, null);
        Incluir("Maré", "mare1", new(2026,1,1), null);
        return fontes.Values.ToArray();
    }
    public static Fonte? Obter(string empresa, string? bairro, DateOnly dia) =>
        Ler().SingleOrDefault(f => f.Empresa == empresa && f.Secao == bairro &&
            dia >= f.Inicio && (f.Fim == null || dia < f.Fim));
}
