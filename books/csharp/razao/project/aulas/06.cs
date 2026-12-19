static partial class Razao
{
    static async Task Diario(NpgsqlConnection db, bool permissivo = false)
    {
        await Contas(db);
        await Alterar(db, """
            create table recibo(chave text primary key, valor bigint not null check(valor>0),
                unique(chave,valor));
            create table movimento(
                ordem bigint generated always as identity primary key,
                chave text unique not null,
                debito int not null references conta,
                credito int not null references conta,
                valor bigint not null check(valor>0),
                estorna text unique references movimento(chave),
                foreign key(chave,valor) references recibo(chave,valor),
                constraint destinos check(debito<>credito));
            create view pernas as
              select ordem,chave,debito conta,valor assinado from movimento
              union all
              select ordem,chave,credito,-valor from movimento;
            insert into recibo values('entrada',1000);
            insert into movimento(chave,debito,credito,valor) values('entrada',1,2,1000);
            """);
        if (permissivo) await Alterar(db, "alter table movimento drop constraint destinos");
    }

    static async Task<long> SaldoVale(NpgsqlConnection db) =>
        (long)(await Valor(db, "select -coalesce(sum(assinado),0)::bigint from pernas where conta=2"))!;

    public static async Task Aula06(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Diario(db, erro);
        await Alterar(db, "insert into recibo values('teste',40)");
        bool recusou = false;
        try { await Alterar(db, "insert into movimento(chave,debito,credito,valor) values('teste',2,2,40)"); }
        catch (PostgresException e) when (e.SqlState == "23514" && e.ConstraintName == "destinos")
        { recusou = true; }
        Console.WriteLine($"recusou={recusou} saldo={await SaldoVale(db)}");
        Exigir(recusou && await SaldoVale(db) == 1000, "proibir uma transferência para a própria conta");
    }
}
