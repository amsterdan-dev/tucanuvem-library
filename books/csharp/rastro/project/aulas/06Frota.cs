public sealed class Frota() : Etapa(6, "12000,2000", "12000,200")
{
    public static async Task Lote(Banco db,int frota,int inicio,int total)
    {
        await using var c=await db.Abrir();
        await using var w=await c.BeginBinaryImportAsync("""
            copy diario(id,carga,instante,ponto,decimos) from stdin (format binary)
            """);
        for (var i=inicio;i<inicio+total;i++)
        {
            var l=Relogio.Marco($"sim/{i}",$"FR{i%frota}",i/frota,"via",i%100);
            await w.StartRowAsync();
            await w.WriteAsync(l.Id);
            await w.WriteAsync(l.Carga);
            await w.WriteAsync(l.Instante.UtcDateTime);
            await w.WriteAsync(l.Ponto);
            await w.WriteAsync(l.Decimos);
        }
        await w.CompleteAsync();
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        async Task Tamanho(int total)
        {
            var bytes=await mesa.Db.Ler("""
                select pg_table_size('diario') || '+' || pg_indexes_size('diario')
                """);
            Console.WriteLine($"lote acumulado={total}, tabela+índices em bytes={bytes}");
        }
        await Tamanho(0);
        for(var inicio=0;inicio<12000;inicio+=6000)
        {
            var sw=Stopwatch.StartNew();
            await Lote(mesa.Db,risco?200:2000,inicio,6000);
            Console.WriteLine($"COPY ms={sw.Elapsed.TotalMilliseconds:F1}");
            await Tamanho(inicio+6000);
        }
        return await mesa.Db.Ler("""
            select count(*) || ',' || count(distinct carga) from diario where id like 'sim/%'
            """);
    }
}
