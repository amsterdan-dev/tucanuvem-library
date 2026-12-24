# 22. Duas mãos na mesma fila

Duas pessoas ajudam a despachar a correspondência atrasada. A primeira está com a ficha A. A segunda pode pegar B sem esperar pela conclusão de A?

Se os avisos são independentes, é mais útil avançar na fila do que garantir ordem global. O PostgreSQL pode bloquear a linha escolhida e fazer outro leitor ignorar linhas bloqueadas. Isso produz uma visão incompleta por escolha. Seria uma péssima consulta de auditoria.

A primeira conexão abre uma transação e segura a ficha A. A segunda usa outra conexão. `for update skip locked` encontra B. O parâmetro `fila%` separa essas fichas didáticas das saídas do turno. O filtro de tentativas é o mesmo que protege o envio. Se o seletor insistisse em uma ficha que o envio já ignora, ela poderia impedir o avanço da fila. Vamos provar essa situação na próxima aula. O método devolve a letra para enxergarmos a escolha. Ele não representa um despachante completo. O bloqueio da segunda conexão acaba quando seu comando termina.

### Arquivo `aulas/22Disparador.cs`

```csharp
public sealed class Disparador() : Etapa(22, "B", "-")
{
    public const string Proxima = """
        select id from caixa where id like $1 and not entregue and tentativas<3
        order by id limit 1 for update skip locked
        """;

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db = mesa.Db;
        await db.Mudar("insert into caixa(id,corpo) values ('filaA','{}'),('filaB','{}')");
        await using var c = await db.Abrir();
        await using var t = await c.BeginTransactionAsync();
        await using var cmd = Banco.Comando(c,Proxima,"fila%");
        Mesa.Exigir((string?)await cmd.ExecuteScalarAsync()=="filaA","primeiro");
        if (risco) await db.Mudar("update caixa set entregue=true where id='filaB'");
        return (await db.Ler(Proxima,"fila%")).Replace("fila","");
    }
}
```

## Faça a prova

Se B já tiver sido entregue, a segunda sessão não vê nenhuma linha disponível e `Banco.Ler` devolve o nosso sinal de ausência. Ainda existe trabalho. Um painel que contasse essa consulta publicaria uma falsa fila vazia.

```bash
docker compose run --rm -T dev bash montar aula 22
docker compose run --rm -T dev bash montar erro 22
docker compose run --rm -T dev bash montar aula 22
```

```text
22 OK | B | alvo B
22 DIVERGIU | - | alvo B
22 OK | B | alvo B
```

Com o atalho, rode `./m aula 22`, depois `./m erro 22` (saída 42) e novamente `./m aula 22`.

## Agora é com você

Como evitar manter uma conexão bloqueada durante os dez segundos de uma chamada externa?

## Uma forma de conferir

Grave dono e vencimento da reserva da mensagem em uma transação curta e confirme antes da chamada. Ao concluir, exija o mesmo dono e uma geração que identifique a concessão. Um trabalhador atrasado pode ter perdido a vez. O receptor precisa continuar tolerando duplicatas.

[O efeito de SKIP LOCKED](https://www.postgresql.org/docs/18/sql-select.html)

---

[A confirmação que nunca voltou](21%20-%20A%20confirma%C3%A7%C3%A3o%20que%20nunca%20voltou.md) · [Sumário](Sum%C3%A1rio.md) · [A ficha que ninguém consegue ler](23%20-%20A%20ficha%20que%20ningu%C3%A9m%20consegue%20ler.md)
