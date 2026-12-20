public sealed class Restauro() : Etapa(34, "0,0", "1,1")
{
    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db = mesa.Db;
        await Ponte.Sair(db,22,"R22");
        await db.Mudar("""
            create table reconstruida as
            select distinct on (carga) carga,estado,versao from passagem
            where not (carga='R22' and versao=$1)
            order by carga,versao desc
            """,risco ? 3 : -1);
        Task<string> Diferencas() => db.Ler("""
            with original as (select carga,estado,versao from agenda),
                 faltas as (table original except all table reconstruida),
                 sobras as (table reconstruida except all table original)
            select (select count(*) from faltas) || ',' || (select count(*) from sobras)
            """);
        var antes = await Diferencas();
        await db.Mudar("insert into reconstruida select * from reconstruida where carga='R22'");
        Mesa.Exigir(await Diferencas()==(risco ? "1,2" : "0,1"),"duplicata invisível");
        return antes;
    }
}
