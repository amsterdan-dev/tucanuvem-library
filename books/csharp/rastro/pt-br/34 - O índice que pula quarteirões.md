# 34. O índice que pula quarteirões

O diário cresce por chegada e o setor de análise quase sempre pede um intervalo curto de tempo. Manter um endereço para cada observação é a única maneira de evitar a leitura de todo o arquivo?

O índice BRIN resume grupos de páginas físicas. Quando mínimos e máximos estão bem agrupados, o banco pode descartar regiões inteiras. Um grupo candidato ainda pode conter linhas fora da consulta. O banco verifica os registros reais. A economia de espaço vem acompanhada dessa verificação adicional.

Criamos cem mil valores em ordem crescente em uma tabela de laboratório. Cada resumo cobre oito páginas. A consulta pede minutos a partir de 60 até antes de 120. Leia o tipo de nó escolhido e os blocos encontrados no cache compartilhado. Um acerto no cache do PostgreSQL não é uma medição direta de tempo de disco.

### Arquivo `aulas/34Blocos.cs`

```csharp
public sealed class Blocos() : Etapa(34, "60", "120")
{
    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        await db.Mudar("create table pistas as select i as minuto from generate_series(0,99999) i");
        await db.Mudar("create index pistas_brin on pistas using brin(minuto) with (pages_per_range=8)");
        await db.Mudar("analyze pistas");
        var corte=risco?180:120;
        var plano=await db.Ler("""
            explain(analyze,buffers,format json)
            select minuto from pistas where minuto >= 60 and minuto < $1
            """,corte);
        Console.WriteLine(plano);
        using var json=JsonDocument.Parse(plano);
        var raiz=json.RootElement[0].GetProperty("Plan");
        Console.WriteLine($"Plano {raiz.GetProperty("Node Type")}, blocos {raiz.GetProperty("Shared Hit Blocks")}");
        return await db.Ler("select count(*) from pistas where minuto>=60 and minuto<$1",corte);
    }
}
```

## Faça a prova

O corte normal seleciona sessenta linhas. Aumentar o fim para 180 dobra a quantidade. O teste fixa a semântica da busca, sem obrigar o planejador a usar um índice específico. No plano completo impresso pelo programa, procure `Index Name` no nó filho de um eventual Bitmap Heap Scan. `Rows Removed by Index Recheck` conta linhas descartadas na rechecagem, sem incluir as que passaram. Se houver uma varredura sequencial, registre essa escolha e procure as linhas removidas pelo filtro.

```bash
docker compose run --rm -T dev bash montar aula 34
docker compose run --rm -T dev bash montar erro 34
docker compose run --rm -T dev bash montar aula 34
```

```text
34 OK | 60 | alvo 60
34 DIVERGIU | 120 | alvo 60
34 OK | 60 | alvo 60
```

Com o atalho, rode `./m aula 34`, depois `./m erro 34` (saída 42) e novamente `./m aula 34`.

## Agora é com você

Em uma cópia, mude a criação da tabela para ordenar por uma permutação dos minutos. O que deve acontecer?

## Uma forma de conferir

Salve a versão anterior fora de `aulas`. Uma experiência reproduzível é acrescentar `order by (i*7919)%100000` ao SELECT de criação. Os valores ainda são os mesmos. Os extremos tendem a se afastar dentro de cada grupo de páginas e o resumo descarta menos blocos. Compare o plano e as linhas após rechecagem. Restaure a ordem da edição depois.

[Resumos de intervalos de blocos físicos](https://www.postgresql.org/docs/18/brin.html) · [Como ler um plano de consulta](https://www.postgresql.org/docs/18/using-explain.html)

---

[O silêncio entre dois sinais](33%20-%20O%20sil%C3%AAncio%20entre%20dois%20sinais.md) · [Sumário](Sum%C3%A1rio.md) · [O atalho que ficou para trás](35%20-%20O%20atalho%20que%20ficou%20para%20tr%C3%A1s.md)
