using Pgvector;
using Pgvector.EntityFrameworkCore;

public partial class Fluxo
{
    static async Task Vagas(ResmaDb db)
    {
        static Vector V(int y)
        {
            var valores = new float[1024];
            valores[0] = 1;
            valores[1] = y;
            return new(valores);
        }
        var q = V(0);
        for (int i = 0; i <= 3; i++)
            db.Add(new Amostra(i == 0 ? "Maré" : "Aurora", "teste", $"P{i}", "teste", V(i)));
        await db.SaveChangesAsync();
        var tarde = await db.Set<Amostra>().OrderBy(x => x.Vetor.CosineDistance(q))
            .Take(3).ToListAsync();
        Assert.Equal(2, tarde.Count(x => x.Empresa == "Aurora"));
        db.Add(new Amostra("Maré", "teste", "P3", "outra empresa", q));
        db.Add(new Amostra("Aurora", "anterior", "P3", "outra geração", q));
        db.Add(new Amostra("Aurora", "teste", "P4", "fora da oferta", q));
        await db.SaveChangesAsync();
        var certa = Vizinhos.Consulta(db, "Aurora", "teste", ["P1","P2","P3"], q);
        Assert.Contains("WHERE", certa.ToQueryString());
        Assert.Equal(new[] { "P1", "P2", "P3" }, await certa.ToArrayAsync());
        var duas = Vizinhos.Consulta(db, "Aurora", "teste", ["P1","P3"], q);
        Assert.Equal(new[] { "P1", "P3" }, await duas.ToArrayAsync());
    }
}
