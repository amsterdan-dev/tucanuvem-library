static partial class Razao
{
    static async Task Contas(NpgsqlConnection db)
    {
        await Alterar(db, """
            drop table if exists movimento, recibo, conta cascade;
            create table conta(id int primary key, nome text unique not null,
                natureza char(1) not null check(natureza in ('D','C')));
            insert into conta values(1,'Caixa','D'),(2,'Vale','C'),(3,'Barraca','C');
            """);
    }

    public static async Task Aula05(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Contas(db);
        if (erro) await Alterar(db, "update conta set natureza='D' where id=$1", Vale);
        var sinal = (int)(await Valor(db,
            "select case when natureza='D' then 1 else -1 end from conta where id=$1", Vale))!;
        long valor = Liquido(new Partida(Caixa, Vale, 1000), Vale) * sinal;
        Console.WriteLine($"vale exibido={valor}");
        Exigir(valor == 1000, "mostrar o que ainda devemos");
    }
}
