global using Pgvector.EntityFrameworkCore;
using Pgvector;

public record Amostra(string Empresa, string Geracao, string Codigo, string Texto, Vector Vetor);
public static class Vizinhos
{
    public static IQueryable<string> Consulta(ResmaDb db, string empresa, string geracao,
        string[] permitidos, Vector pergunta) => db.Set<Amostra>().AsNoTracking()
        .Where(a => a.Empresa == empresa && a.Geracao == geracao && permitidos.Contains(a.Codigo))
        .OrderBy(a => a.Vetor.CosineDistance(pergunta)).ThenBy(a => a.Codigo)
        .Select(a => a.Codigo).Take(3);
}
