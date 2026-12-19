# 14. Até onde chegou a gravação

A cooperativa esperava três registros. Chegaram dois. O funcionário do depósito diz que já guardou os dois na mesa dele. Ana abre a consulta usada pelo caixa. O que deveria aparecer?

Vamos transformar uma diferença de ponto de vista em um teste. O funcionário terá uma conexão com o PostgreSQL e o caixa terá outra. O contrato desta aula exige que o lote incompleto desapareça inteiro quando a conferência falhar.

## Prepare um banco descartável

A partir daqui cada aula de banco começa esvaziando as tabelas `ofertas` e `recibo` com `TRUNCATE`. Execute uma aula por vez na bancada isolada do capítulo 1. Só use o banco fictício criado pelo Compose. Nunca aponte a variável `PG` para dados de trabalho. Para manter dois estudos em paralelo, dê nomes de projeto diferentes a duas extrações do pacote.

```bash
docker compose up -d --wait db
docker compose exec -T db psql -U postgres -d feira -v ON_ERROR_STOP=1 -c 'SELECT current_database()'
./m sql -c 'SELECT current_database()'
```

`exec` entra no serviço que já está em execução. `-d feira` seleciona a base e `ON_ERROR_STOP` impede o cliente de continuar depois de um erro SQL. O atalho `sql` já traz essas opções. No programa usamos [Npgsql](https://www.npgsql.org/doc/basic-usage.html), o driver que fala o protocolo do PostgreSQL. O endereço `db` vem do nome do serviço na rede do Compose.

## Duas conclusões diferentes

Em `aulas/14.cs` construa primeiro `Copiar`. O [COPY](https://www.postgresql.org/docs/18/sql-copy.html) permite transferir muitas linhas em uma operação. `STDIN` indica que os dados chegam pela conexão. A base não precisa abrir o arquivo do aluno. No [modo binário do Npgsql](https://www.npgsql.org/doc/copy.html) cada coluna tem posição e tipo exatos. Um inteiro e uma decisão booleana são escritos com representações diferentes. Mantenha a ordem declarada no comando.

```csharp
static partial class Esteira
{
    static async Task<NpgsqlConnection> Abrir()
    {
        var db = new NpgsqlConnection(Environment.GetEnvironmentVariable("PG"));
        await db.OpenAsync();
        return db;
    }

    static async Task Preparar(NpgsqlConnection db)
    {
        const string sql = """
            CREATE TABLE IF NOT EXISTS ofertas (
                feira int NOT NULL, numero int NOT NULL, centavos int NOT NULL,
                saldo int NOT NULL, aceita boolean NOT NULL, PRIMARY KEY (feira, numero));
            CREATE TABLE IF NOT EXISTS recibo (
                feira int PRIMARY KEY, origem text NOT NULL, ultima int NOT NULL);
            TRUNCATE ofertas, recibo
            """;
        await using var cmd = new NpgsqlCommand(sql, db);
        await cmd.ExecuteNonQueryAsync();
    }

    static async Task<long> Contar(NpgsqlConnection db, int feira)
    {
        await using var cmd = new NpgsqlCommand("SELECT count(*) FROM ofertas WHERE feira=$1", db);
        cmd.Parameters.AddWithValue(feira);
        return (long)(await cmd.ExecuteScalarAsync())!;
    }

    static async Task Copiar(NpgsqlConnection db, int feira, Oferta[] lote, bool[] aceita,
                             CancellationToken token)
    {
        await using var carga = await db.BeginBinaryImportAsync(
            "COPY ofertas(feira,numero,centavos,saldo,aceita) FROM STDIN (FORMAT BINARY)", token);
        for (int i = 0; i < lote.Length; i++)
        {
            token.ThrowIfCancellationRequested();
            carga.StartRow();
            carga.Write(feira, NpgsqlDbType.Integer);
            carga.Write(lote[i].Numero, NpgsqlDbType.Integer);
            carga.Write(lote[i].Centavos, NpgsqlDbType.Integer);
            carga.Write(lote[i].Saldo, NpgsqlDbType.Integer);
            carga.Write(aceita[i], NpgsqlDbType.Boolean);
        }
        if (await carga.CompleteAsync(token) != (ulong)lote.Length)
            throw new InvalidDataException("quantidade");
    }

    public static async Task Aula14(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Preparar(db);
        Oferta[] lote = [new(1, 790, 6), new(2, -1, 3)];
        try
        {
            await using var tx = await db.BeginTransactionAsync();
            await Copiar(db, 14, lote, await Conferir(lote, default), default);
            if (erro) await tx.CommitAsync();
            if (lote.Length != 3) throw new InvalidDataException("faltou a terceira");
            await tx.CommitAsync();
        }
        catch (InvalidDataException e) when (e.Message == "faltou a terceira") {}
        await using var observador = await Abrir();
        long visiveis = await Contar(observador, 14);
        Console.WriteLine($"visíveis={visiveis}");
        Exigir(visiveis == 0, "lote publicado cedo");
    }
}
```

`CompleteAsync` encerra o envio e informa o número de linhas que o comando recebeu. Ele só sabe das duas que enviamos. Quem conhece a promessa de três é o programa. Para dar tempo a essa segunda verificação, abrimos uma transação antes de copiar. A transação reúne operações sob uma decisão de confirmar ou desfazer. Enquanto ela estiver aberta, a própria conexão pode ver suas alterações.

`await using` garante o descarte dos recursos quando saímos do escopo, inclusive por exceção. Se a transação ainda estiver pendente, o descarte a reverte. O modo defeituoso chama `CommitAsync` cedo demais. A exceção posterior ainda informa a falta da terceira linha, mas a transação já acabou.

```bash
docker compose run --rm -T dev bash montar 14 aula
docker compose run --rm -T dev bash montar 14 erro

./m aula 14
./m erro 14
docker compose run --rm -T dev bash validar 14
```

Consulte o banco imediatamente depois de cada modo com `./m sql -c 'SELECT * FROM ofertas ORDER BY numero'`. No defeito, as duas linhas aparecem, inclusive a recusada com `aceita` falsa. Na versão corrigida, `visíveis=0`. Se você executar a validação completa, o último estado será o da recuperação.

## Transferência e espera

O código usa escritas síncronas no importador. Uma chamada `Write` pode precisar esvaziar o buffer na conexão. Por isso o trabalho desta etapa ainda pode ocupar um trabalhador enquanto espera pelo banco. No nosso desenho há um único gravador. Para muitos gravadores ou uma conexão distante, compare com `StartRowAsync` e `WriteAsync`, incluindo cancelamento, custo de cada chamada e latência do restante do serviço.

**Oficina.** Um lote de boletos foi confirmado. O programa parou antes de escrever em um arquivo local que terminou. Podemos mandar o lote outra vez?

**Conferência.** O arquivo local ignora uma confirmação que o banco já aceitou. Uma repetição pode cobrar duas vezes ou colidir com uma chave existente. Vamos colocar a prova da conclusão na mesma transação que os registros.

---

[A outra ponta da fila](13%20-%20A%20outra%20ponta%20da%20fila.md) · [Sumário](Sum%C3%A1rio.md) · [O número escrito no recibo](15%20-%20O%20n%C3%BAmero%20escrito%20no%20recibo.md)
