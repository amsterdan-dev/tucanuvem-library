# 15. A conta que só nasce depois da saída

O motorista ainda está no pátio quando a equipe tenta fechar a conta. Mais tarde, chegam duas fichas com durações de 31 e 32 minutos. O valor é o mesmo. São a mesma afirmação?

A origem da conta importa para contestar o pagamento. A identidade é a carga, o fato cobrado inclui a duração e o resultado é o valor registrado na emissão. Recalcular faturas antigas a cada leitura faria uma mudança de tabela de preços reescrever o passado.

A instrução `insert ... select` só encontra origem elegível depois da saída. É seguro para este modelo porque saiu é terminal. Em disputa, a chave da fatura escolhe uma emissão. A leitura seguinte distingue repetição da mesma duração de um pedido incompatível. Carga ausente e permanência em aberto ainda compartilham a mesma recusa.

Considere a mensagem `{"carga":"F15"}`. Ela não afirma que a permanência durou zero minutos. Se virasse uma conta gratuita, a chave da carga impediria registrar os 31 minutos quando o comprovante chegasse. A proteção começa antes do SQL, na leitura do JSON. Depois de confirmar a saída, o teste envia essa mensagem, espera 400 e verifica que nenhuma fatura foi criada. Só então passa o tempo medido ao caixa.

### Arquivo `aulas/15Fatura.cs`

```csharp
using System.Text.Json.Serialization;

public record Conta(string Carga, [property: JsonRequired] int Minutos);

public sealed class Fatura() : Etapa(15, "409,201,200,1250", "409,201,409,1250")
{
    public override string Sql => """
        create table if not exists fatura(
          carga text primary key, minutos int not null, valor int not null check(valor>=0))
        """;

    public static async Task<int> Emitir(Banco db, Conta p)
    {
        if (p.Minutos is < 0 or > 1440 || !Pedido.CodigoValido(p.Carga)) return 400;
        var valor = new BlocoIniciado().Centavos(p.Minutos);
        var n = await db.Mudar("""
            insert into fatura select carga,$2,$3 from agenda
            where carga=$1 and estado='saiu' on conflict do nothing
            """,p.Carga,p.Minutos,valor);
        if (n == 1) return 201;
        return await db.Ler("select 1 from fatura where carga=$1 and minutos=$2",p.Carga,p.Minutos)
            == "1" ? 200 : 409;
    }
    public override void Mapear(WebApplication app, Banco db)
    {
        app.MapPost("/faturas",async (Conta p) => Results.StatusCode(await Emitir(db,p)));
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db = mesa.Db;
        await Reenvio.Reservar(db,new Pedido(15,"F15","Mar"));
        var p = new Conta("F15",31);
        await Portaria.Mover(db,new Movimento("F15",1,"patio"));
        var a = await mesa.Post("/faturas", p);
        await Portaria.Mover(db,new Movimento("F15",2,"saiu"));
        Mesa.Exigir(await mesa.Post("/faturas",new { carga=p.Carga })==400,
            "duração ausente virou fatura");
        Mesa.Exigir(await db.Ler("select count(*) from fatura where carga='F15'")=="0",
            "a recusa gravou uma fatura");
        var b = await mesa.Post("/faturas", p);
        var c = await mesa.Post("/faturas", p with { Minutos = risco ? 32 : 31 });
        Mesa.Exigir(await db.Ler("select minutos from fatura where carga='F15'")=="31",
            "a repetição trocou a duração");
        return $"{a},{b},{c},{await db.Ler("select valor from fatura where carga='F15'")}";
    }
}
```

## O que observar

O banco conserva também os minutos. Aos 31 e aos 32 a conta dá R$ 12,50. Se alguém trocar a duração original pela da tentativa recusada, olhar apenas o dinheiro deixará passar o erro. É por isso que o teste lê os minutos de volta.

O primeiro 409 protege a cobrança prematura. O 201 marca a emissão e o 200 reconhece uma repetição. Trocar 31 por 32 no último pedido devolve 409 e preserva os 1250 centavos. Investigue tanto a recusa quanto o valor mantido.

```bash
docker compose run --rm -T dev bash montar aula 15
docker compose run --rm -T dev bash montar erro 15
docker compose run --rm -T dev bash montar aula 15
```

```text
15 OK | 409,201,200,1250 | alvo 409,201,200,1250
15 DIVERGIU | 409,201,409,1250 | alvo 409,201,200,1250
15 OK | 409,201,200,1250 | alvo 409,201,200,1250
```

Com o atalho, rode `./m aula 15`, depois `./m erro 15` (saída 42) e novamente `./m aula 15`.

## Agora é com você

De onde veio a duração? Seria seguro permitir que a transportadora a enviasse ao caixa de produção?

## Uma forma de conferir

Aqui um operador de estudo fornece o dado. Em produção, exija uma origem autorizada, preserve os registros de início e fim com sua precisão e documente o procedimento de correção. Uma rota aberta a qualquer cliente permitiria reduzir o tempo declarado.

[Conflitos de inserção no PostgreSQL](https://www.postgresql.org/docs/18/sql-insert.html) · [O que outra transação consegue ver](https://www.postgresql.org/docs/18/transaction-iso.html)

---

[O minuto de doze reais e cinquenta](14%20-%20O%20minuto%20de%20doze%20reais%20e%20cinquenta.md) · [Sumário](Sum%C3%A1rio.md) · [A balança fala em segundos](16%20-%20A%20balan%C3%A7a%20fala%20em%20segundos.md)
