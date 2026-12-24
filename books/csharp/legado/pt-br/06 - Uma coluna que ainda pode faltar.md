# 6. Uma coluna que ainda pode faltar

A nova consulta precisa saber se a peça está pronta. O programa que fecha o turno ainda só sabe escrever letras. Não podemos trocar os dois ao mesmo tempo. O que precisa existir na primeira segunda-feira da mudança?

Desenhe uma ficha com duas colunas. Na primeira, mantenha o selo exatamente como chegou. Na segunda, escreva o estado por extenso apenas quando souber de onde veio. Na manhã da instalação a segunda coluna pode ficar inteira em branco. Isso nos permite testar o formato antes de confiar nele.

## Acrescente sem preencher

Esse é o primeiro passo de uma [mudança paralela](https://martinfowler.com/bliki/ParallelChange.html). Expandimos a estrutura, migramos o uso e só depois retiramos a dependência antiga. Há um custo imediato. Durante a convivência precisamos dizer qual dos dois campos manda. Até o capítulo 13 a resposta será sempre o selo.

Em `aulas/06.cs` adicione `estado` do tipo `text` sem valor padrão. Aceite apenas três textos conhecidos quando houver informação. Como impedir `ok` sem inventar um destino para a ficha 44?

```csharp
static partial class Legado
{
    static async Task Expandir(NpgsqlConnection db)
    {
        await Alterar(db,"""
            alter table ficha add column estado text;
            alter table ficha add constraint conhecido
              check (estado in ('lavando','pronta','entregue')) not valid;
            """);
    }

    static async Task<string> Codigo(Func<Task> operacao)
    {
        try { await operacao(); return "aceito"; }
        catch (PostgresException e) { return e.SqlState; }
    }

    static async Task<long> Pendentes(NpgsqlConnection db) =>
        (long)(await Valor(db,"select count(*) from ficha where estado is null"))!;

    public static async Task Aula06(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Preparar(db);
        await Expandir(db);
        if (erro) await Alterar(db,"alter table ficha drop constraint conhecido");
        var codigo = await Codigo(() => Alterar(db,"update ficha set estado='ok' where id=42"));
        long faltam = await Pendentes(db);
        Console.WriteLine($"resultado={codigo} lacunas={faltam}");
        if (erro && (codigo != "aceito" || faltam != 4 || await Anterior(42) != Sim))
            throw new Exception("controle do estado inválido");
        Exigir(codigo == "23514" && faltam == 5 && await Anterior(42) == Sim, "admitir lacunas sem admitir um estado inventado");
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

O programa imprime `23514`, a violação da restrição de verificação, e cinco lacunas. Um `CHECK` rejeita a expressão falsa. Quando `estado` é nulo, a comparação da lista não produz verdadeiro nem falso. A linha passa. Estude a explicação do [PostgreSQL para as restrições](https://www.postgresql.org/docs/18/ddl-constraints.html). Precisaremos de outra regra quando as lacunas deixarem de ser aceitáveis.

O detalhe `NOT VALID` adia a verificação das linhas que já existiam quando a regra foi instalada. Não desliga a proteção das escritas seguintes. No erro retiramos a restrição e o banco aceita `ok`. A contagem de lacunas cai para quatro, embora a qualidade da informação tenha piorado.

## Faça uma pergunta à instalação antiga

```bash
./m aula 06
./m sql -c "select id, selo, estado is null as pendente from ficha order by id"
```

A consulta anterior continua lendo SIM para a 42. Ela pede `selo` pelo nome. Um exportador que consumisse `select *` pela posição teria outro risco. Procure esse consumidor antes de liberar a mudança.

Em uma tabela grande, [ALTER TABLE](https://www.postgresql.org/docs/18/sql-altertable.html) pode esperar por um bloqueio mesmo quando o preenchimento foi adiado. Avalie transações longas, estabeleça tempo máximo de espera e ensaie a mudança numa cópia representativa. Cinco linhas provam a regra, sem estimar o tempo de bloqueio de um cadastro de milhões de pessoas.

---

[O que se perde na tradução](05%20-%20O%20que%20se%20perde%20na%20tradu%C3%A7%C3%A3o.md) · [Sumário](Sum%C3%A1rio.md) · [Quando o turno antigo grava de novo](07%20-%20Quando%20o%20turno%20antigo%20grava%20de%20novo.md)
