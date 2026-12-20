# 18. O aviso que aguarda o próximo turno

No fim do expediente falta energia. A equipe recupera o banco e encontra a saída registrada. Como saber se havia trabalho pendente sem procurar um papel ao lado de cada terminal?

Na mesma transação da saída vamos gravar uma obrigação de envio. Chamamos a tabela de outbox. Ela permite fechar o portão sem esperar o outro programa. O preço é aceitar um período em que o outro lado ainda desconhece o fato e operar uma fila que pode crescer.

![A linha pontilhada cruza a confirmação. Até ali os três registros aparecem ou desaparecem juntos.](imagens/aula18.png)

A linha pontilhada cruza a confirmação. Até ali os três registros aparecem ou desaparecem juntos.

O primeiro gatilho já grava a passagem. O segundo só reage a uma passagem de saída. A dupla carga e versão dá origem ao identificador da mensagem. O corpo carrega tipo com versão de formato e o instante registrado. O número no final da identidade distingue mudanças da carga. O número em `saida.v1` identifica a linguagem do contrato.

### Arquivo `aulas/18Caixa.cs`

```csharp
public sealed class Caixa() : Etapa(18, "1,1", "0,0")
{
    public override string Sql => """
        create table if not exists caixa(
          id text primary key, corpo jsonb not null,
          entregue boolean not null default false, tentativas int not null default 0);
        create or replace function enfileirar() returns trigger language plpgsql as $$
        declare chave text := new.carga || ':' || new.versao;
        begin
          insert into caixa(id,corpo)
          values(chave,jsonb_build_object('tipo','saida.v1','id',chave,
              'carga',new.carga,'instante',new.instante));
          return new;
        end $$;
        create or replace trigger publicar after insert on passagem
          for each row when(new.estado='saiu') execute function enfileirar()
        """;
    public override void Mapear(WebApplication app, Banco db)
    {
        app.MapGet("/eventos/{id}", async Task<IResult> (string id) =>
        {
            var json = await db.Ler("select corpo::text from caixa where id=$1",id);
            return json == "-" ? Results.NotFound() : Results.Text(json,"application/json");
        });
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db = mesa.Db;
        await Reenvio.Reservar(db,new Pedido(17,"S17","Mar"));
        await Portaria.Mover(db,new Movimento("S17",1,"patio"));
        await using (var c = await db.Abrir())
        {
            await using var t = await c.BeginTransactionAsync();
            await using var cmd = Banco.Comando(c,"update agenda set estado='saiu',versao=3 where carga='S17'");
            await cmd.ExecuteNonQueryAsync();
            if (!risco) await t.CommitAsync();
        }
        var saiu = await db.Ler("select count(*) from agenda where carga='S17' and estado='saiu'");
        var aviso = await db.Ler("select count(*) from caixa where id='S17:3'");
        return $"{saiu},{aviso}";
    }
}
```

## Escolha o limite

Toda chamada entre módulos exige um acordo. Se o caixa ler diretamente a tabela da portaria, uma renomeação pode atravessar o programa sem aviso do compilador. A fatura atual ainda tem esse acoplamento. A caixa de saída experimenta outra relação. A equipe do destino depende de um contrato de mensagem menor e pode usar tecnologia diferente. Em troca, o operador precisa saber responder onde está cada pendência. Guarde essa diferença para justificar a escolha final.

## Faça a prova

A transação do ensaio grava o estado e deixa os gatilhos agir. Com confirmação vemos um estado final e um aviso. Ao sair sem confirmar, outra conexão vê zero de cada. Esse segundo resultado é uma reversão correta e contraria o objetivo particular de entregar uma saída. Um par 1 e 0 seria indício de perda.

```bash
docker compose run --rm -T dev bash montar aula 18
docker compose run --rm -T dev bash montar erro 18
docker compose run --rm -T dev bash montar aula 18
```

```text
18 OK | 1,1 | alvo 1,1
18 DIVERGIU | 0,0 | alvo 1,1
18 OK | 1,1 | alvo 1,1
```

Com o atalho, rode `./m aula 18`, depois `./m erro 18` (saída 42) e novamente `./m aula 18`.

## Agora é com você

O que acontece com saídas que já existiam antes da instalação do segundo gatilho?

## Uma forma de conferir

Nenhum aviso é criado por instalar o gatilho. Planeje preencher a caixa a partir das passagens antigas, com a mesma regra de identidade e reconciliação. Confirme se os destinatários desejam receber esses fatos antigos. Uma ativação silenciosa pode fazer meses de histórico parecerem movimentos de hoje.

[Quando o PostgreSQL dispara um gatilho](https://www.postgresql.org/docs/18/sql-createtrigger.html) · [Como evitar o efeito duplicado de uma mensagem](https://learn.microsoft.com/pt-br/dotnet/architecture/microservices/multi-container-microservice-net-applications/subscribe-events)

---

[Quem deve saber da saída](17%20-%20Quem%20deve%20saber%20da%20sa%C3%ADda.md) · [Sumário](Sum%C3%A1rio.md) · [Uma língua comum para dois programas](19%20-%20Uma%20l%C3%ADngua%20comum%20para%20dois%20programas.md)
