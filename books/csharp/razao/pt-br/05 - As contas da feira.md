# 5. As contas da feira

Rita olha para a tela e pergunta por que o vale de dez reais aparece com sinal negativo no caderno do programador. Você precisa explicar essa diferença sem mudar o que aconteceu no caixa.

## Separe memória e apresentação

Na aula anterior nosso cálculo somava débitos e subtraía créditos em todas as contas. Isso simplifica a prova de equilíbrio. Para apresentar a posição do vale na linguagem da feira, precisamos saber qual lado normalmente aumenta aquela conta. Chamaremos essa propriedade de **natureza**.

| Código | Conta | Natureza neste exercício | Leitura apresentada |
| --- | --- | --- | --- |
| 1 | Caixa | Devedora | Débitos menos créditos |
| 2 | Vale | Credora | Créditos menos débitos |
| 3 | Barraca | Credora | Créditos menos débitos |

Se o vale recebeu um crédito de 1.000, a conta interna dá -1.000. Ao ler pela natureza credora, obtemos 1.000 ainda devidos. Usar valor absoluto pareceria equivalente aqui. Guarde essa proposta para o teste final da página.

## Abra o banco em aulas/05.cs

Examine `Abrir` em `Base.cs`. A conexão usa a variável `PG` do Compose. `Comando` associa valores aos parâmetros posicionais. `Alterar` executa a instrução e devolve a quantidade de linhas afetadas quando aplicável. `Valor` traz a primeira coluna da primeira linha. Consulte o [guia do Npgsql](https://www.npgsql.org/doc/basic-usage.html) para acompanhar a vida de uma conexão.

A rotina `Contas` limpa as tabelas do laboratório, inclusive os objetos dependentes. Nunca aponte a composição para outro banco. Crie as três contas com identificadores fixos. Na falha, dê ao vale a natureza errada.

```csharp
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
```

```bash
docker compose run --rm -T dev bash montar 05 aula
docker compose run --rm -T dev bash montar 05 erro

./m aula 05
./m erro 05
docker compose run --rm -T dev bash validar 05
```

## Confira por outro caminho

```bash
docker compose exec -T db psql -U postgres -d feirinha -v ON_ERROR_STOP=1 -c "select * from conta order by id"
./m erro 05
echo $?
./m sql -c "select * from conta order by id"
./m aula 05
./m sql -c "select * from conta order by id"
```

A validação já terminou com a versão certa. Procure D, C e C na primeira consulta. Ao repetir o erro, espere o código 42 e veja o segundo valor virar D. A terceira consulta deve mostrar a volta do C.

Agora suponha que duas vendas gastem 1.400 contra 1.000. A obrigação com o vale ultrapassou o limite e a leitura de disponibilidade deveria acusar -400. O valor absoluto mostraria 400 disponíveis. A natureza preserva a diferença entre uma posição regular e o indício de uma falha. Em breve vamos provocar exatamente esse erro com duas conexões.

---

[Dois lados da mesma história](04%20-%20Dois%20lados%20da%20mesma%20hist%C3%B3ria.md) · [Sumário](Sum%C3%A1rio.md) · [Uma linha que já nasce equilibrada](06%20-%20Uma%20linha%20que%20j%C3%A1%20nasce%20equilibrada.md)
