# 34. O quadro desapareceu

Uma falha apagou a cópia de consulta do supervisor. O arquivo de passagens sobreviveu. A equipe quer saber se consegue reconstruir a situação atual de cada carga.

Reconstruir uma visão exige que o histórico contenha os fatos necessários. Para saber o último estado basta escolher a maior versão de cada carga. Para recompor a agenda completa seriam necessários também hora, empresa e outras informações que a tabela de passagens não contém.

`distinct on` conserva a primeira linha de cada grupo na ordenação definida. Versão decrescente põe o fim primeiro. A prova guarda o resultado em outra tabela e compara triplas de carga, estado e versão. `except` encontra fatos esperados ausentes. Mantemos o quadro de origem intacto como testemunha.

### Arquivo `aulas/34Restauro.cs`

```csharp
public sealed class Restauro() : Etapa(34, "0 lacunas", "1 lacunas")
{
    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db = mesa.Db;
        await Ponte.Sair(db,22,"R22");
        await db.Mudar("""
            create table reconstruida as
            select distinct on (carga) carga,estado,versao from passagem
            where not (carga='R22' and versao=$1)
            order by carga,versao desc
            """,risco ? 3 : -1);
        var faltas = await db.Ler("""
            select count(*) from (
                select carga,estado,versao from agenda
                except select carga,estado,versao from reconstruida
            ) delta
            """);
        return $"{faltas} lacunas";
    }
}
```

## Faça a prova

Sem a última passagem de R22, tanto o quadro quanto a cópia ainda têm uma linha dessa carga. O estado e a versão revelam a divergência. Este é um ensaio de reconstrução lógica. Uma perda do banco inteiro incluiria o histórico. Para essa ameaça são necessários cópia externa, restauração em outro ambiente e medição da perda e do tempo.

```bash
docker compose run --rm -T dev bash montar aula 34
docker compose run --rm -T dev bash montar erro 34
docker compose run --rm -T dev bash montar aula 34
```

```text
34 OK | 0 lacunas | alvo 0 lacunas
34 DIVERGIU | 1 lacunas | alvo 0 lacunas
34 OK | 0 lacunas | alvo 0 lacunas
```

Com o atalho, rode `./m aula 34`, depois `./m erro 34` (saída 42) e novamente `./m aula 34`.

## Agora é com você

Uma carga fantasma na cópia apareceria na consulta de diferenças? Que consulta falta?

## Uma forma de conferir

A operação é direcional. Acrescente a comparação inversa e verifique a unicidade de carga na cópia. Para encontrar um evento intermediário perdido mesmo com a versão final certa, confira a continuidade das versões por carga. Reconstruir o último estado não certifica todo o histórico.

[Comandos, conexões e parâmetros no Npgsql](https://www.npgsql.org/doc/basic-usage.html) · [O que outra transação consegue ver](https://www.postgresql.org/docs/18/transaction-iso.html)

---

[Uma coluna atravessa duas versões](33%20-%20Uma%20coluna%20atravessa%20duas%20vers%C3%B5es.md) · [Sumário](Sum%C3%A1rio.md) · [O turno das onze](35%20-%20O%20turno%20das%20onze.md)
