# 34. O quadro desapareceu

Uma falha apagou a cópia de consulta do supervisor. O arquivo de passagens sobreviveu. A equipe quer saber se consegue reconstruir a situação atual de cada carga.

Reconstruir uma visão exige que o histórico contenha os fatos necessários. Para saber o último estado basta escolher a maior versão de cada carga. Para recompor a agenda completa seriam necessários também hora, empresa e outras informações que a tabela de passagens não contém.

`distinct on` conserva a primeira linha de cada grupo na ordenação definida. Versão decrescente põe o fim primeiro. A prova guarda o resultado em outra tabela e compara triplas de carga, estado e versão. `except` encontra fatos esperados ausentes. Mantemos o quadro de origem intacto como testemunha.

Imagine duas listas. Na agenda real há `R22, saiu, 3`. Na cópia aparece `R22, patio, 2`. As duas têm uma linha. Falta a versão certa e sobra a errada. Vamos imprimir esses dois números nessa ordem.

`EXCEPT` lê a diferença da esquerda para a direita. Inverter as tabelas revela o que só a cópia tem. A palavra `ALL` preserva a quantidade de repetições. Se a carga correta aparecer duas vezes na cópia, a segunda passagem pela comparação devolve uma sobra. O teste guarda o resultado inicial, acrescenta uma duplicata de propósito e exige que o segundo número aumente. Imprimimos o resultado anterior à duplicação.

### Arquivo `aulas/34Restauro.cs`

```csharp
public sealed class Restauro() : Etapa(34, "0,0", "1,1")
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
        Task<string> Diferencas() => db.Ler("""
            with original as (select carga,estado,versao from agenda),
                 faltas as (table original except all table reconstruida),
                 sobras as (table reconstruida except all table original)
            select (select count(*) from faltas) || ',' || (select count(*) from sobras)
            """);
        var antes = await Diferencas();
        await db.Mudar("insert into reconstruida select * from reconstruida where carga='R22'");
        Mesa.Exigir(await Diferencas()==(risco ? "1,2" : "0,1"),"duplicata invisível");
        return antes;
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
34 OK | 0,0 | alvo 0,0
34 DIVERGIU | 1,1 | alvo 0,0
34 OK | 0,0 | alvo 0,0
```

Com o atalho, rode `./m aula 34`, depois `./m erro 34` (saída 42) e novamente `./m aula 34`.

## Agora é com você

A equipe excluiu sem querer a passagem intermediária de R22. Para simular isso, na cópia de trabalho, troque `risco ? 3 : -1` por `risco ? 3 : 2`. O que a aula saudável ainda conseguirá provar? O que faltaria para garantir uma história completa?

## Uma forma de conferir

A versão 3 continua presente. O controle ainda dá `0,0`, mesmo sem a versão 2 na leitura usada para reconstruir o quadro. Para comprovar continuidade a partir de 1, agrupe as passagens por carga e compare o menor número, o maior e a quantidade de versões distintas. Para R22, 1 e 3 são dois números onde esperávamos três. Confira também o último número contra uma fonte independente. Restaure a consulta antes de prosseguir.

[Comandos, conexões e parâmetros no Npgsql](https://www.npgsql.org/doc/basic-usage.html) · [O que outra transação consegue ver](https://www.postgresql.org/docs/18/transaction-iso.html)

[Diferenças de conjuntos e o efeito de ALL no PostgreSQL](https://www.postgresql.org/docs/18/queries-union.html)

---

[Uma coluna atravessa duas versões](33%20-%20Uma%20coluna%20atravessa%20duas%20vers%C3%B5es.md) · [Sumário](Sum%C3%A1rio.md) · [O turno das onze](35%20-%20O%20turno%20das%20onze.md)
