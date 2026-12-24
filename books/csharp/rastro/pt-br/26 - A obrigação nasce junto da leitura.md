# 26. A obrigação nasce junto da leitura

Nara recebeu sucesso do servidor. O programa reiniciou antes de avisar o analista de temperatura. Há como descobrir o que falta sem procurar em todas as viagens?

Uma fila durável pode guardar o trabalho pendente no mesmo banco que guarda o fato. Assim a aceitação da observação e a obrigação de processá-la têm a mesma confirmação. A decisão evita o intervalo entre inserir a leitura e mandar uma segunda ordem independente. Também cria uma escrita extra em cada chegada.

O gatilho roda após uma inserção efetiva. A pendência contém só o id. O valor de temperatura e a hora continuam no diário. Repetir uma mensagem aceita anteriormente não cria linha nova no diário nem dispara o gatilho de inserção para aquela linha. Quando o lote de importação entrar com esse esquema, também passará pela regra.

Uma tarefa na fila, sozinha, não prova que o servidor reconheceu o segundo envio. Talvez tenha gravado o primeiro e recusado o seguinte. Antes de contar a pendência, confira os dois resultados de `Gravar`. Queremos 201 na primeira chamada e 200 na segunda. Só depois faz sentido perguntar se há trabalho repetido.

Se manteve a API aberta em outra janela, reinicie-a com esta aula montada. O gatilho atua nas novas inserções. Uma leitura anterior não ganha uma tarefa apenas por ser reenviada com o mesmo identificador. Para acompanhar a fila pela API, use uma carga e uma leitura novas.

### Arquivo `aulas/26Pendencia.cs`

```csharp
public sealed class Pendencia() : Etapa(26, "1", "0")
{
    public override string Sql => """
        create table if not exists pendente(id text primary key references diario(id) on delete cascade);
        create or replace function acordar() returns trigger language plpgsql as $$
        begin
          insert into pendente values(new.id);
          return new;
        end $$;
        create or replace trigger acordar after insert on diario
          for each row execute function acordar()
        """;

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        var evento=Relogio.Marco("p26","T26",15,"ponte");
        Mesa.Exigir(await Diario.Gravar(db,evento)==201,"leitura não aceita");
        Mesa.Exigir(await Diario.Gravar(db,evento)==200,"reenvio não reconhecido");
        if(risco) await db.Mudar("delete from pendente where id='p26'");
        return await db.Ler("select count(*) from pendente where id='p26'");
    }
}
```

## Faça a prova

Gravamos a mesma leitura duas vezes e esperamos uma pendência. A contraprova remove a obrigação sem produzir o efeito. O diário continua saudável. Se instalar o gatilho num banco antigo, agende uma conferência das leituras anteriores. O gatilho não sai procurando gravações já feitas.

```bash
docker compose run --rm -T dev bash montar aula 26
docker compose run --rm -T dev bash montar erro 26
docker compose run --rm -T dev bash montar aula 26
```

```text
26 OK | 1 | alvo 1
26 DIVERGIU | 0 | alvo 1
26 OK | 1 | alvo 1
```

Com o atalho, rode `./m aula 26`, depois `./m erro 26` (saída 42) e novamente `./m aula 26`.

## Agora é com você

Há um detalhe arriscado em `on delete cascade`. Que compromisso ele transfere à limpeza de dados?

## Uma forma de conferir

Apagar a leitura remove também a pendência vinculada. A limpeza precisa proteger trabalho incompleto ou movê-lo com seus dados para uma fonte durável. Na aula de retenção testaremos essa decisão. A fila resolve a interrupção de uma aplicação, sem garantir sobrevivência à perda do próprio banco.

[Quando o PostgreSQL dispara um gatilho](https://www.postgresql.org/docs/18/sql-createtrigger.html) · [Como evitar o efeito duplicado de uma mensagem](https://learn.microsoft.com/pt-br/dotnet/architecture/microservices/multi-container-microservice-net-applications/subscribe-events)

---

[A fila que cabe no bolso](25%20-%20A%20fila%20que%20cabe%20no%20bolso.md) · [Sumário](Sum%C3%A1rio.md) · [Um lote sai por inteiro](27%20-%20Um%20lote%20sai%20por%20inteiro.md)
