using System.Data;
using Npgsql;

static class Repeticao
{
    public static async Task<int> Disputar(NpgsqlDataSource fonte, bool reler)
    {
        const string turno = "entrada";
        const IsolationLevel nivel = IsolationLevel.Serializable;
        await using var a = await fonte.OpenConnectionAsync();
        await using var b = await fonte.OpenConnectionAsync();
        await Dados.Preparar(a, turno);

        int anterior;
        await using (var ta = await a.BeginTransactionAsync(nivel))
        await using (var tb = await b.BeginTransactionAsync(nivel))
        {
            int lia = await Dados.Contar(a, turno);
            anterior = await Dados.Contar(b, turno);
            if (lia != 2 || anterior != 2) return 20;
            await Saida.Registrar(a, turno, "Lia");
            await ta.CommitAsync();
            try
            {
                await Saida.Registrar(b, turno, "Rui");
                await tb.CommitAsync();
                return 20;
            }
            catch (PostgresException erro) when (erro.SqlState == "40001")
            {
                Console.WriteLine($"tentativa=1 conflito={erro.SqlState}");
            }
        }

        await using (var nova = await b.BeginTransactionAsync(nivel))
        {
            int baseDaDecisao = reler ? await Dados.Contar(b, turno) : anterior;
            bool permitir = baseDaDecisao > 1;
            if (permitir) await Saida.Registrar(b, turno, "Rui");
            await nova.CommitAsync();
            Console.WriteLine($"tentativa=2 base={baseDaDecisao} autorizada={permitir}");
        }
        return await Cobertura.Auditar(fonte, turno);
    }
}
