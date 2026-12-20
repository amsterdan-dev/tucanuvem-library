# 17. A fronteira do meio-dia

A primeira equipe fecha o movimento da manhã enquanto a segunda registra os veículos da tarde. Uma passagem exatamente ao meio-dia entra em qual arquivo?

Particionar significa dividir um conjunto lógico em partes físicas com uma regra clara de encaminhamento. Uma aplicação pode continuar consultando a relação principal. Se a condição da consulta informar o intervalo adequado, o banco pode descartar partições inteiras antes de procurar linhas. É preciso conferir o plano.

A tabela reduzida guarda o minuto do dia. `from` inclui o limite inicial e `to` exclui o final. A primeira faixa vai de zero até antes de 720. Consultamos `tableoid` e a relação de catálogo `pg_class` para descobrir a tabela física de cada linha. Os nomes no resultado vêm do próprio banco.

### Arquivo `aulas/17Faixa.cs`

```csharp
public sealed class Faixa() : Etapa(17, "manha,tarde", "manha,manha")
{
    public override string Sql => """
        create table if not exists faixa(minuto int not null,id text not null)
            partition by range(minuto);
        create table if not exists manha partition of faixa for values from (0) to (720);
        create table if not exists tarde partition of faixa for values from (720) to (1440)
        """;

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        await db.Mudar("insert into faixa values (719,'A'),($1,'B')",risco?719:720);
        return await db.Ler("""
            select string_agg(t.relname,',' order by f.id)
            from faixa f join pg_class t on t.oid=f.tableoid
            """);
    }
}
```

## Antes de conferir

Com 719 e 720 os registros ficam em partes diferentes. Repetir 719 envia ambos à manhã. A tabela não tem uma partição padrão. Um valor 1440 produziria erro. Converta o instante e o dia com cuidado antes de usar a técnica no diário real.

```bash
docker compose run --rm -T dev bash montar aula 17
docker compose run --rm -T dev bash montar erro 17
docker compose run --rm -T dev bash montar aula 17
```

```text
17 OK | manha,tarde | alvo manha,tarde
17 DIVERGIU | manha,manha | alvo manha,tarde
17 OK | manha,tarde | alvo manha,tarde
```

Com o atalho, rode `./m aula 17`, depois `./m erro 17` (saída 42) e novamente `./m aula 17`.

## Agora é com você

Por que não substituir imediatamente o diário por uma versão particionada por instante e manter exatamente a mesma chave primária?

## Uma forma de conferir

Na tabela particionada, a garantia de unicidade precisa incluir as colunas de particionamento nas condições usuais do PostgreSQL. Um id repetido com outra hora poderia escapar de uma chave composta. Avalie uma tabela independente para identidades ou outra forma de separar os dados. Preserve a prova de repetição da aula 3.

[Partições por faixa e eliminação de partições](https://www.postgresql.org/docs/18/ddl-partitioning.html)

---

[Duas fotografias do mesmo turno](16%20-%20Duas%20fotografias%20do%20mesmo%20turno.md) · [Sumário](Sum%C3%A1rio.md) · [A transportadora que ocupa um servidor inteiro](18%20-%20A%20transportadora%20que%20ocupa%20um%20servidor%20inteiro.md)
