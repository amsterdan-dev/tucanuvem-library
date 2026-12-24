# 11. O que aconteceu entre a entrada e a saída

O caixa recebeu uma contestação. No quadro há apenas a palavra saiu. A equipe precisa descobrir se houve entrada, em que ordem e a partir de qual versão.

Uma linha mutável responde como estamos. Um histórico responde como chegamos aqui. Os dois precisam concordar. Se cada rota gravar seu próprio histórico, basta esquecer uma delas para criar um buraco. Um gatilho centraliza essa obrigação, ao custo de uma escrita indireta que o leitor do C# pode não perceber.

O gatilho roda para cada inclusão e atualização de estado. `new` contém os valores resultantes. A chave composta impede registrar duas situações para a mesma versão. Um erro no registro aborta também a mudança principal. Ordenamos pelo número da versão. O horário de início da transação fornecido por `now()` pode coincidir em várias gravações.

### Arquivo `aulas/11Historico.cs`

```csharp
public sealed class Historico() : Etapa(11, "reservada>patio>saiu", "reservada>patio")
{
    public override string Sql => """
        create table if not exists passagem(
          carga text, versao int, estado text not null, instante timestamptz not null default now(),
          primary key(carga,versao));
        create or replace function registrar() returns trigger language plpgsql as $$
        begin
          insert into passagem(carga,versao,estado) values(new.carga,new.versao,new.estado);
          return new;
        end $$;
        create or replace trigger registrar after insert or update of estado on agenda
          for each row execute function registrar()
        """;

    public override void Mapear(WebApplication app, Banco db)
    {
        app.MapGet("/historico/{carga}",async (string carga) =>
            await db.Ler("select string_agg(estado,'>' order by versao) from passagem where carga=$1",carga));
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db = mesa.Db;
        var p = new Pedido(12,"H12","Mar");
        Mesa.Exigir(await Reenvio.Reservar(db,p)==201,"reserva");
        Mesa.Exigir(await Portaria.Mover(db,new Movimento(p.Carga,1,"patio"))==204,"entrada");
        var saida = await Portaria.Mover(db,new Movimento(p.Carga,risco ? 1 : 2,"saiu"));
        Mesa.Exigir(saida == (risco ? 409 : 204),"versão da saída");
        return await mesa.Http.GetStringAsync("/historico/H12");
    }
}
```

## O que observar

A prova espera três palavras. A versão antiga na saída interrompe o caminho em pátio. A ausência da terceira passagem pode indicar uma decisão legitimamente rejeitada. Confira o status da tentativa antes de acusar perda de histórico. As reservas anteriores à instalação do gatilho não ganham um passado automaticamente. Lemos o histórico pela mesma rota HTTP do cliente. Em uma bancada persistente, use uma carga nova para observar as três passagens. O mesmo cuidado vale para avisos de saída depois da aula 18.

```bash
docker compose run --rm -T dev bash montar aula 11
docker compose run --rm -T dev bash montar erro 11
docker compose run --rm -T dev bash montar aula 11
```

```text
11 OK | reservada>patio>saiu | alvo reservada>patio>saiu
11 DIVERGIU | reservada>patio | alvo reservada>patio>saiu
11 OK | reservada>patio>saiu | alvo reservada>patio>saiu
```

Com o atalho, rode `./m aula 11`, depois `./m erro 11` (saída 42) e novamente `./m aula 11`.

## Agora é com você

O registro serviria para descobrir qual funcionário efetuou a passagem?

## Uma forma de conferir

Ainda não. Há identidade de carga, versão, situação e hora. Faltam identidade autenticada do operador, política de retenção e proteção contra alterações pelo próprio usuário da aplicação. Uma tabela com o nome histórico não oferece por si só essas garantias.

[Quando o PostgreSQL dispara um gatilho](https://www.postgresql.org/docs/18/sql-createtrigger.html)

---

[A vaga presa pelo guindaste](10%20-%20A%20vaga%20presa%20pelo%20guindaste.md) · [Sumário](Sum%C3%A1rio.md) · [O nome na prancheta](12%20-%20O%20nome%20na%20prancheta.md)
