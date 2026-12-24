# 5. Quando alguém esquece o filtro

A oficina recebeu uma planilha com serviços antigos. Para descobrir quais já chegaram, uma rotina pergunta diretamente ao banco quantas fichas existem. Ninguém escolheu a oficina ainda. Se o programa responder “duas”, já revelou algo sobre os demais clientes. A resposta mais segura para essa conta sem contexto é zero.

## Siga uma linha até a saída

Reabra `Preparar`. A tabela guarda fichas de todas as empresas. O PostgreSQL permite decidir quais linhas uma conta pode encontrar ou gravar. Essa decisão se chama segurança em nível de linha, ou RLS. Aplique o teste à ficha `('mare',7,'Revisão')`, supondo que a sessão acaba de receber `ipe`.

1. `GRANT` permite à conta executar a operação na tabela.
2. `USING` compara a oficina da linha existente com a oficina atual. Para a Maré, a comparação falha. A linha fica fora do conjunto que a conta pode consultar ou alterar.
3. `WITH CHECK` testa a linha que a operação pretende deixar gravada. Mesmo partindo de uma ficha visível da Ipê, trocar sua empresa para Maré viola a regra.

`current_setting` com `true` devolve nulo quando a configuração está ausente. `nullif` trata também o valor vazio. A comparação precisa resultar verdadeira para liberar a linha. Sem uma empresa definida, nenhuma passa. Confira [como o PostgreSQL combina as políticas](https://www.postgresql.org/docs/18/sql-createpolicy.html) antes de criar uma segunda regra. Duas políticas permissivas podem ampliar o conjunto visível.

## Faça a mesma pergunta com outra conta

Em `aulas/05.cs` envie os valores como parâmetros, abra uma transação e observe a mesma conexão antes e depois de escolher Ipê. A tentativa de inclusão indevida precisa chegar ao servidor. Capturar uma exceção genérica permitiria que uma queda da conexão fosse confundida com uma rejeição correta.

```csharp
static partial class Condominio
{
    static async Task Definir(NpgsqlConnection db, string empresa, bool local = true)
    {
        await Valor(db, "SELECT set_config('app.empresa',$1,$2)", empresa, local);
    }

    static async Task<long> Contar(NpgsqlConnection db) =>
        (long)(await Valor(db, "SELECT count(*) FROM fichas"))!;

    public static async Task Aula05(bool erro, string[] args)
    {
        await Preparar();
        await using var db = await Abrir(erro ? "postgres" : "atendente");
        await using var tx = await db.BeginTransactionAsync();
        long antes = await Contar(db);
        await Definir(db, "ipe");
        long depois = await Contar(db);
        string? servico = await Valor(db, "SELECT servico FROM fichas WHERE numero=7") as string;
        Console.WriteLine($"sem contexto={antes} com contexto={depois}");
        if (erro && (antes != 2 || depois != 2))
            throw new Exception("controle da consulta administrativa");
        Exigir(antes == 0 && depois == 1 && servico == "Pintura", "consulta ampla");
        int inseridas = await Alterar(db, "INSERT INTO fichas(empresa,numero,servico) VALUES ('ipe',8,'Teste')");
        if (inseridas != 1) throw new Exception("controle da inclusão local");
        Console.WriteLine("inclusão da Ipê autorizada");
        try
        {
            await Alterar(db, "INSERT INTO fichas(empresa,numero,servico) VALUES ('mare',8,'Indevida')");
            throw new Exception("escrita indevida");
        }
        catch (PostgresException e) when (e.SqlState == "42501")
        {
            Console.WriteLine($"escrita bloqueada={e.SqlState}");
        }
        await tx.RollbackAsync();
    }
}
```

```bash
docker compose run --rm -T dev bash montar 05 aula
docker compose run --rm -T dev bash montar 05 erro

./m aula 05
./m erro 05
docker compose run --rm -T dev bash validar 05
```

Espere `sem contexto=0 com contexto=1` e `escrita bloqueada=42501`. O código indica privilégio insuficiente. Como separar uma recusa pela política da ausência da permissão de inserir qualquer linha? Procure `inclusão da Ipê autorizada` antes da recusa. Com a mesma conta e na mesma transação, a ficha 8 da Ipê entrou e a 8 da Maré foi bloqueada. As chaves das duas estavam livres. Uma instrução recusada deixa a transação em erro. Encerramos com reversão, desfazendo também a inclusão de teste. Na contraprova o superusuário vê duas fichas antes e depois da escolha. O teste interrompe o caminho antes da inclusão.

## Use o próprio terminal do banco

```bash
docker compose exec -T db psql -U postgres -d oficinas -v ON_ERROR_STOP=1 -c 'SELECT current_database()'
./m sql -c 'SELECT current_database()'
./m sql -c "BEGIN; SET LOCAL ROLE atendente; SELECT set_config('app.empresa','ipe',true); SELECT * FROM fichas; COMMIT"
```

O atalho fixa o banco de laboratório e interrompe em caso de erro. A terceira chamada assume a conta da aplicação apenas dentro da transação. Espere Pintura. Retire o `SELECT set_config` e repita em outra chamada. O conjunto volta a ficar vazio.

A [documentação de RLS](https://www.postgresql.org/docs/18/ddl-rowsecurity.html) explica por que superusuários e contas com `BYPASSRLS` escapam da política mesmo com `FORCE`. Há outro limite importante. Quem pode executar SQL arbitrário como atendente pode declarar outra oficina nessa configuração. A defesa cobre uma consulta esquecida dentro de uma aplicação que resolve a empresa corretamente. Mantenha credenciais administrativas separadas, comandos parametrizados e autorização antes de definir o contexto. Uma importação que aceite a oficina escrita em cada linha da planilha quebraria essa premissa.

---

[Uma tabela para duas empresas](04%20-%20Uma%20tabela%20para%20duas%20empresas.md) · [Sumário](Sum%C3%A1rio.md) · [A conexão que mudou de mãos](06%20-%20A%20conex%C3%A3o%20que%20mudou%20de%20m%C3%A3os.md)
