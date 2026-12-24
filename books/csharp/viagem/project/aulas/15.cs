static partial class Viagem
{
    public static async Task Aula15(bool erro, string[] args)
    {
        await Preparar();
        await using var db = await Abrir("central");
        await using var tx = await db.BeginTransactionAsync();
        await Alterar(db, """
            CREATE TABLE IF NOT EXISTS sinais(id text PRIMARY KEY, ultimo timestamptz);
            TRUNCATE sinais;
            INSERT INTO mov VALUES ('V7','estornar'),('V8','confirmada'),('V9','embarcar'),
                ('V6','cobrar'),('V5','liberar'),('V4','recusada'),('V3','cancelada');
            INSERT INTO sinais VALUES
                ('V7',now()-interval '16 minutes'),
                ('V8',now()-interval '1 day'),
                ('V9',now()-interval '2 seconds'),('V5',now()-interval '15 minutes');
            """);
        var fila = await Valor(db, """
            SELECT string_agg(m.id,',' ORDER BY m.id)
              FROM mov m LEFT JOIN sinais s ON m.id=s.id
             WHERE m.estado NOT IN ('confirmada','recusada','cancelada')
               AND ($1=false OR m.estado<>'estornar')
               AND (s.ultimo IS NULL OR s.ultimo < now()-interval '15 minutes')
            """, erro) as string;
        await tx.CommitAsync();
        Console.WriteLine($"pedem atenção={fila}");
        if (erro && fila != "V6") throw new Exception("controle da fila sem estorno");
        Exigir(fila == "V6,V7", "pendência invisível");
    }
}
