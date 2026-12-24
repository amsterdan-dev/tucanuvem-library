# 12. Quem pode mudar o passado

Uma pessoa recebeu a tarefa de conferir as vendas. Ao abrir o programa ela vê um botão para excluir linhas antigas. A interface pode esconder esse botão. Quem impedirá que uma ferramenta diferente execute a mesma exclusão?

## Desenhe uma função com o mínimo necessário

A pessoa precisa ler recibos, movimentos e os lados usados no cálculo. Não precisa alterar a origem nem apagar a história. Vamos criar um papel de banco chamado `conferencia` e conceder leitura sobre os objetos do exercício.

O PostgreSQL separa a identidade usada para abrir a conexão das permissões que um papel recebe. Na bancada a conexão de preparação tem poder amplo. Usamos `SET ROLE` em outra conexão para testar os direitos efetivos durante a conferência. O papel é `NOLOGIN`. Não criamos uma conta externa nem uma senha.

## Programe a prova em aulas/12.cs

Comece pelas leituras permitidas. Use a conexão sob o papel `conferencia` para consultar o saldo na visão e cruzar o recibo do suco com o movimento de 200 nas duas tabelas. Depois tente alterar o destino de uma partida e excluir uma venda conhecida. A função `Negada` só aceita como negativa esperada o código 42501, de privilégio insuficiente. Um nome de tabela errado ou uma falha de conexão precisa aparecer como erro do teste.

```csharp
static partial class Razao
{
    static async Task<bool> Negada(NpgsqlConnection db, string sql)
    {
        try { await Alterar(db, sql); return false; }
        catch (PostgresException e) when (e.SqlState == "42501") { return true; }
    }

    public static async Task Aula12(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Diario(db);
        await Pagar("suco",200);
        if (await Valor(db,"select 1 from pg_roles where rolname='conferencia'") == null)
            await Alterar(db, "create role conferencia nologin");
        await Alterar(db, "grant select on movimento,recibo,pernas to conferencia");
        if (erro) await Alterar(db, "grant delete on movimento to conferencia");
        await using var leitor = await Abrir();
        await Alterar(leitor, "set role conferencia");
        long saldo = await SaldoVale(leitor);
        var venda = await Valor(leitor, """
            select r.valor from recibo r join movimento m using(chave,valor)
            where r.chave='suco' and m.debito=2 and m.credito=3
            """);
        Exigir(venda is 200L, "conferir o recibo e a venda de suco");
        bool bloqueouEdicao = await Negada(leitor, "update movimento set credito=1 where chave='suco'");
        bool bloqueouExclusao = await Negada(leitor, "delete from movimento where chave='suco'");
        Console.WriteLine($"leu={saldo} bloqueou update={bloqueouEdicao} bloqueou delete={bloqueouExclusao}");
        Exigir(saldo == 800 && bloqueouEdicao && bloqueouExclusao && await Orfaos(db) == 0,
            "proteger o histórico contra o operador");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 12 aula
docker compose run --rm -T dev bash montar 12 erro

./m aula 12
./m erro 12
docker compose run --rm -T dev bash validar 12
```

O caminho correto permite ler 800 e bloqueia as duas mudanças. No defeito damos ao papel um [GRANT](https://www.postgresql.org/docs/18/sql-grant.html) adicional de exclusão. A atualização continua bloqueada. Uma única operação permitida a mais já permite fazer o recibo perder seu lançamento.

## Tente enganar o controle

Imagine que o programa abra uma conexão sem acesso a tabela alguma. As duas operações destrutivas podem falhar, mas a conferência do saldo também. Em `aulas/12.cs` da cópia de estudo, troque `grant select on movimento,recibo,pernas to conferencia` por `grant select on pernas to conferencia` e rode `./m aula 12`. Mesmo que a leitura do saldo funcione, a consulta às tabelas deve falhar. Procure o SQLSTATE 42501 na exceção do PostgreSQL. Para ver também o código de saída do processo, execute `echo $?` imediatamente depois de `./m aula 12`. Restaure a concessão de leitura sobre os três objetos e rode `./m aula 12` outra vez. Repita a mesma ideia para um relatório que deve exibir os dados de apenas uma filial. Verifique uma linha autorizada e outra de fora.

## Até onde vai a demonstração?

A sessão privilegiada do laboratório pode abandonar o papel. Uma aplicação externa não deveria receber essa sessão. Separe o proprietário que migra tabelas, o escritor da operação e o leitor. Conceda somente a superfície necessária. Na feira ainda usamos o proprietário para montar e executar as vendas. As provas de imutabilidade desta página dizem respeito ao papel de conferência.

Também não consolidamos uma autorização por pessoa, nem uma trilha externa resistente à ação de administradores. Se esse requisito existir, será preciso tratar retenção, segregação de funções e evidência fora da mesma fronteira de confiança. O saldo correto de hoje não prova sozinho que ninguém tocou no passado.

---

[Desfazer sem apagar](11%20-%20Desfazer%20sem%20apagar.md) · [Sumário](Sum%C3%A1rio.md) · [Um extrato que explica o saldo](13%20-%20Um%20extrato%20que%20explica%20o%20saldo.md)
