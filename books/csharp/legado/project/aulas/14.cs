static partial class Legado
{
    static async Task Inverter(NpgsqlConnection db)
    {
        await Alterar(db,"""
            create or replace function espelhar() returns trigger
            language plpgsql as $$
            begin
              if tg_op = 'INSERT' and new.selo is not null then
                raise exception 'inserção antiga' using errcode='55000';
              end if;
              new.selo := case new.estado when 'lavando' then 'L'
                when 'pronta' then 'P' when 'entregue' then 'E' end;
              return new;
            end $$;
            create or replace function recusar_turno() returns trigger
            language plpgsql as $$
            begin
              raise exception 'turno antigo' using errcode='55000';
            end $$;
            create trigger bloquear_turno before update of selo on ficha
              for each row execute function recusar_turno();
            """);
    }

    static async Task<int> Baixar(int id, Encontro? ponto = null)
    {
        await using var db = await Abrir();
        if (ponto != null)
        {
            if (await Estado(db,id) != "pronta") return 409;
            await ponto.Esperar();
        }
        return await Alterar(db,"""
            update ficha set estado='entregue' where id=$1 and estado='pronta'
            """,id) == 1 ? 204 : 409;
    }

    public static async Task Aula14(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Migrar(db);
        if (!erro)
        {
            await Inverter(db);
            string repetido = await Codigo(() => Turno(42,"P "));
            var selo = await Valor(db, "select selo from ficha where id=42");
            Console.WriteLine($"mesmo selo={repetido} preservado=[{selo}]");
            Exigir(repetido == "55000" && selo is "P ", "recusar a repetição do turno");
        }
        int resposta = await Baixar(42);
        var visto = await Anterior(42);
        string tardio = await Codigo(() => Turno(42,"L"));
        Console.WriteLine($"baixa={resposta} leitura antiga={visto.Corpo} turno={tardio}");
        if (erro && (resposta != 204 || visto != Sim || tardio != "aceito" || await Estado(db,42) != "lavando"))
            throw new Exception("controle da escrita pela ponte anterior");
        Exigir(resposta == 204 && visto == Nao && tardio == "55000" &&
            await Estado(db,42) == "entregue" && await Baixar(42) == 409, "proteger a nova autoridade de escrita");

        await using (var tx = await db.BeginTransactionAsync())
        {
            await Alterar(db,"insert into ficha(id,estado) values(46,'pronta'),(48,'lavando')");
            Exigir(await Valor(db,"select selo from ficha where id=46") is "P" &&
                await Valor(db,"select selo from ficha where id=48") is "L",
                "traduzir a primeira gravação");
            string antigo = await Codigo(() => Alterar(db,"insert into ficha(id,selo) values(47,'P')"));
            Exigir(antigo == "55000","recusar inclusão com selo");
            await tx.RollbackAsync();
        }
        if (await Baixar(41) != 409 || await Estado(db,41) != "lavando")
            throw new Exception("a 41 ainda está na lavagem");
        var junto = new Encontro();
        var dueto = await Task.WhenAll(Baixar(45,junto), Baixar(45,junto));
        Array.Sort(dueto);
        Console.WriteLine($"gravador novo={string.Join(",",dueto)}");
        Exigir(dueto.SequenceEqual([204,409]) && await Estado(db,45) == "entregue" &&
            await Anterior(45) == Nao && (long)(await Valor(db,"select count(*) from ficha"))! == 5,
            "dar baixa uma única vez pela nova coluna");
    }
}
