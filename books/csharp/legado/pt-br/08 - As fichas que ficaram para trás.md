# 8. As fichas que ficaram para trás

A lavanderia vai trabalhar durante a conversão. Para não segurar todas as fichas, combinamos escolher até duas por vez. O turno está com a 41. Sobram a 42, a 43, a 44 e a 45. Quantas conseguimos resolver agora?

A 44 ainda é uma pergunta para Joana. Restam três traduzíveis e livres. Quando o programa buscar o terceiro lote, encontrará zero. Ainda assim haverá duas lacunas. Vamos construir uma situação em que esse resultado seja inevitável, sem contar com um computador especialmente rápido.

## Segure a primeira ficha de propósito

No arquivo `aulas/08.cs` abra uma transação separada. Use `FOR UPDATE` para bloquear a 41 sem mudar a letra. A consulta que separa o lote recebe `SKIP LOCKED`. Ao encontrar a linha ocupada, pode seguir adiante. A [documentação de SELECT](https://www.postgresql.org/docs/18/sql-select.html) explica por que essa visão parcial é útil para trabalho em fila e perigosa para uma conferência final.

Escolha uma ordem estável. Exclua as linhas já preenchidas e as impossíveis de traduzir. Caso contrário, a 44 pode voltar em todas as passagens e manter o processo ocupado indefinidamente. Antes de preencher os estados, tente reabrir a 43. Por que consultar apenas `old.estado` permitiria dar outra vez uma peça já entregue? O selo E é a evidência disponível. A tentativa deve falhar com `23514` e deixar a coluna nova vazia.

```csharp
static partial class Legado
{
    static async Task<int> Lote(NpgsqlConnection db) => await Alterar(db,"""
        with grupo as (
          select id from ficha
          where estado is null and decifrar(selo) is not null
          order by id limit 2 for update skip locked
        )
        update ficha f set estado=decifrar(f.selo) from grupo g where f.id=g.id
        """);

    static async Task<int> Varrer(NpgsqlConnection db)
    {
        int total = 0, n;
        while ((n = await Lote(db)) != 0) total += n;
        return total;
    }

    static async Task Iniciar(NpgsqlConnection db)
    {
        await Preparar(db);
        await Expandir(db);
        await Ponte(db);
    }

    public static async Task Aula08(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Iniciar(db);
        var reabertura = await Codigo(() => Turno(43,"P"));
        Exigir(reabertura == "23514" && await Estado(db,43) is null &&
            await Valor(db,"select selo from ficha where id=43") is "E",
            "proteger uma entrega antes de preencher o estado");
        await using var turno = await Abrir();
        await using var tx = await turno.BeginTransactionAsync();
        await Valor(turno,"select id from ficha where id=41 for update");
        int lote = await Lote(db);
        int resto = await Varrer(db);
        Console.WriteLine($"reabertura={reabertura} lotes={lote}+{resto}");
        Exigir(lote == 2 && resto == 1, "limitar os lotes com a 41 ocupada");
        int primeiro = lote + resto;
        long faltam = await Pendentes(db);
        await tx.CommitAsync();
        int repetido = erro ? 0 : await Varrer(db);
        Console.WriteLine($"antes={primeiro} lacunas={faltam} retomada={repetido}");
        if (erro && (primeiro != 3 || faltam != 2 || await Pendentes(db) != 2 ||
                     await Estado(db,41) != null || await Estado(db,44) != null))
            throw new Exception("controle da linha ocupada");
        Exigir(primeiro == 3 && faltam == 2 && repetido == 1 &&
            await Pendentes(db) == 1 && await Estado(db,44) is null &&
            await Varrer(db) == 0, "voltar à linha que estava ocupada");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 08 aula
docker compose run --rm -T dev bash montar 08 erro

./m aula 08
./m erro 08
docker compose run --rm -T dev bash validar 08
```

Confira `reabertura=23514 lotes=2+1` e `antes=3 lacunas=2 retomada=1`. Medir só o total de três esconderia uma consulta que ignorasse o limite de duas fichas. A primeira varredura altera duas linhas e depois uma. Ao confirmar a transação do turno liberamos a 41. O segundo percurso a encontra porque volta a procurar linhas pendentes desde o início. A última chamada retorna zero. A 44 segue intacta.

No erro tratamos o fim da primeira varredura como prova de conclusão. Um marcador que guardasse apenas o maior número já visitado também pularia a 41. Recomeçar funciona aqui porque as próprias linhas guardam o progresso e a função produz o mesmo resultado para a mesma entrada.

## Escolha quanto trabalho cabe num lote

Cada chamada a `Lote` usa uma instrução fora de uma transação explícita do migrador. Seus bloqueios terminam ao fim da transação daquela instrução. Envolver todo o laço numa única transação mudaria esse custo. O gatilho do capítulo anterior continua ativo e confirma a representação derivada.

Numa base grande meça duração, espera, linhas pendentes por motivo e atraso de réplicas. Considere um índice que encontre pendências, incluindo o custo de mantê-lo. Defina limite de tempo e pausas entre lotes. Nosso laço termina sobre cinco linhas estáveis. Uma fila alimentada continuamente precisa de orçamento. Para reconstruir um índice de busca, pergunte também quais alterações chegaram depois da varredura.

---

[Quando o turno antigo grava de novo](07%20-%20Quando%20o%20turno%20antigo%20grava%20de%20novo.md) · [Sumário](Sum%C3%A1rio.md) · [O caso que precisa de uma pessoa](09%20-%20O%20caso%20que%20precisa%20de%20uma%20pessoa.md)
