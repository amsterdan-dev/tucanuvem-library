# 20. A cópia que ainda vê o pátio

A equipe da estrada já vê o caminhão em movimento. A central regional abre uma segunda tela e o veículo ainda está no pátio. Como provar que a divergência é atraso de cópia?

Uma réplica mantém outra representação dos dados para atender leituras ou continuar uma operação após falha. Com propagação assíncrona a escrita pode ser confirmada antes de chegar à cópia. O atraso reduz a atualidade da leitura. Exigir confirmação adicional desloca o custo para a escrita e pode torná-la indisponível durante uma interrupção.

Usamos outra tabela como réplica lógica de uma posição. `Replicar` lê a visão e insere ou substitui um registro. Guardamos junto o id da notícia aplicada. O programa é deliberadamente sequencial. Ele modela o atraso, sem configurar um segundo servidor, envio de WAL ou eleição. Os dois lados compartilham a mesma máquina.

### Arquivo `aulas/20Replica.cs`

```csharp
public sealed class Replica() : Etapa(20, "via,via", "via,patio")
{
    public override string Sql => "create table if not exists copia(carga text primary key,ponto text,id text)";
    public static Task<int> Replicar(Banco db,string carga) => db.Mudar("""
        insert into copia select carga,ponto,id from atual where carga=$1
        on conflict (carga) do update set ponto=excluded.ponto,id=excluded.id
        """,carga);

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        await Diario.Gravar(db,Relogio.Marco("cp1","T20",840,"patio"));
        await Replicar(db,"T20");
        await Diario.Gravar(db,Relogio.Marco("cp2","T20",900,"via"));
        if (!risco) await Replicar(db,"T20");
        var atual=await db.Ler("select id from atual where carga='T20'");
        var espelho=await db.Ler("select id from copia where carga='T20'");
        Console.WriteLine($"origem={atual}, cópia={espelho}");
        Mesa.Exigir(atual=="cp2" && espelho==(risco?"cp1":"cp2"),"a cópia tem a versão errada");
        return $"{await Posicao.Atual(db,"T20")},{await db.Ler("select ponto from copia where carga='T20'")}";
    }
}
```

## Na bancada

Observe a linha de versões. No controle, o identificador `cp2` aparece dos dois lados. No ensaio atrasado, a origem tem `cp2`, mas a cópia ainda tem `cp1`. Seria possível obter dois textos iguais para o local e ainda ter versões diferentes, por exemplo se duas medições sucessivas ocorrerem no pátio. Comparar a identidade permite ver esse atraso.

Copiamos o pátio, registramos a estrada e decidimos se a segunda transferência ocorre. O par via e pátio mostra visões diferentes. Compare os ids antes de usar relógios de máquinas diferentes para medir atraso. Uma implementação concorrente precisaria impedir que uma transferência antiga sobrescrevesse outra mais nova.

```bash
docker compose run --rm -T dev bash montar aula 20
docker compose run --rm -T dev bash montar erro 20
docker compose run --rm -T dev bash montar aula 20
```

```text
20 OK | via,via | alvo via,via
20 DIVERGIU | via,patio | alvo via,via
20 OK | via,via | alvo via,via
```

Com o atalho, rode `./m aula 20`, depois `./m erro 20` (saída 42) e novamente `./m aula 20`.

## Agora é com você

Como garantir que Nara veja a própria atualização sem obrigar todas as outras telas a esperar?

## Uma forma de conferir

Devolva uma referência da escrita confirmada. Encaminhe a leitura dela para a origem ou espere a cópia demonstrar que incorporou essa versão. Defina um prazo e o que fazer se a prova demorar. Um id aleatório por si só não define uma ordem de aplicação. O protocolo precisa oferecer essa informação.

[O que o PostgreSQL envia a uma réplica](https://www.postgresql.org/docs/18/warm-standby.html)

---

[Acrescentar uma máquina muda o mapa](19%20-%20Acrescentar%20uma%20m%C3%A1quina%20muda%20o%20mapa.md) · [Sumário](Sum%C3%A1rio.md) · [Duas respostas entre três](21%20-%20Duas%20respostas%20entre%20tr%C3%AAs.md)
