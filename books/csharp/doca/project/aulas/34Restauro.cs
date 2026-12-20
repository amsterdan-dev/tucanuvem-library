public sealed class Restauro() : Etapa(34, "0 lacunas", "1 lacunas")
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
        var faltas = await db.Ler("""
            select count(*) from (
                select carga,estado,versao from agenda
                except select carga,estado,versao from reconstruida
            ) delta
            """);
        return $"{faltas} lacunas";
    }
}
