# 6. Uma linha que já nasce equilibrada

A atendente mostra duas folhas. Na primeira ela anotou “retirar sete do vale”. Na segunda deveria ter escrito “acrescentar sete à barraca”. Uma rajada de vento levou a segunda antes que ela terminasse. Podemos construir um formato em que os dois lados fiquem na mesma folha?

## Faça uma partida caber em uma linha

Para cada operação deste livro há uma conta debitada, uma creditada e uma quantidade única. As colunas são obrigatórias. O banco exige que as contas existam, que sejam diferentes e que a quantidade seja positiva. Como só há uma quantidade, um lado não pode receber sete e o outro seis.

O recibo identifica uma intenção de negócio. Um lançamento precisa apontar para o mesmo código e valor do recibo. A chave composta permite verificar esse par. A coluna `estorna` vai identificar a operação original quando houver uma devolução.

## Construa duas formas de ler

Em `aulas/06.cs` crie a tabela `movimento` e a visão `pernas`. A tabela é a fonte. A visão mostra uma linha por lado com sinais opostos. `union all` mantém todas as ocorrências. Usar uma união que tente eliminar repetições pode esconder registros que mereciam ser contados.

```csharp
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
```

```bash
docker compose run --rm -T dev bash montar 06 aula
docker compose run --rm -T dev bash montar 06 erro

./m aula 06
./m erro 06
docker compose run --rm -T dev bash validar 06
```

## Provoque uma partida inútil

O teste tenta transferir quarenta centavos do vale para ele próprio. Na versão boa a [restrição de verificação](https://www.postgresql.org/docs/18/ddl-constraints.html) chamada `destinos` rejeita a linha. Verificamos nome e código do erro para não confundir uma falha de acesso com sucesso da regra. Sem a restrição, o saldo aparente continua em 1.000. Uma verificação exclusiva do saldo deixaria entrar o movimento sem efeito.

Veja o diário pela visão.

```bash
docker compose exec -T db psql -U postgres -d feirinha -c "select chave,conta,assinado from pernas order by ordem,conta"
./m sql -c "select chave,conta,assinado from pernas order by ordem,conta"
./m sql -c "select * from recibo order by chave"
```

A carga tem dois lados. Há ainda um detalhe incômodo na versão correta. Compare as chaves das duas últimas consultas. O recibo `teste` foi gravado antes da tentativa inválida e ficou sem movimento. A chave estrangeira exige um recibo para cada partida. Ela não obriga cada recibo a ter uma partida.

O próximo capítulo transforma as duas gravações numa única decisão. Essa mudança vai proteger a relação que as colunas, sozinhas, ainda deixam escapar.

---

[As contas da feira](05%20-%20As%20contas%20da%20feira.md) · [Sumário](Sum%C3%A1rio.md) · [O recibo e o lançamento](07%20-%20O%20recibo%20e%20o%20lan%C3%A7amento.md)
