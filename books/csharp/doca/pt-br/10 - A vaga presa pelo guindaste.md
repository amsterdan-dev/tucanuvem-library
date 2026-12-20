# 10. A vaga presa pelo guindaste

Às 11h a vaga está livre, mas o guindaste está comprometido até 11h40. Lia precisa dos dois. Como evitar que uma recusa deixe o quadro ocupado?

Tratar cada gravação como um serviço separado exigiria lidar com a falha entre duas confirmações. Hoje os registros moram no mesmo banco. Uma transação delimita um compromisso conjunto. O preço é manter uma conexão e suas travas até que o segundo passo termine. Não inclua uma conversa telefônica ou uma chamada remota nessa janela.

![Siga apenas uma tentativa que conseguiu a vaga. A decisão do equipamento determina se a vaga sobrevive.](imagens/aula10.png)

Siga apenas uma tentativa que conseguiu a vaga. A decisão do equipamento determina se a vaga sobrevive.

O exemplo fixa trinta minutos de uso a partir da hora marcada. Os dois comandos compartilham a mesma conexão aberta com uma transação. Se o segundo não inserir nada, sair do método descarta a transação pendente. A primeira linha desaparece também. O parâmetro `parcial` existe apenas para a experiência, fora da entrada HTTP.

Repare no custo de manter duas portas de entrada. Se `/reservas` recusar uma carga com barra e `/combo` a aceitar, será possível fechar a operação sem conseguir consultar o histórico pelo endereço. O pedido traz a mesma regra para as duas portas. Na prova, tentamos ainda omitir a hora pelo caminho conjunto antes de disputar o guindaste.

### Arquivo `aulas/10Combo.cs`

```csharp
public sealed class Combo() : Etapa(10, "409,livre", "409,ocupada")
{
    public static async Task<int> Marcar(Banco db, Pedido p, bool parcial = false)
    {
        if (!p.Valido()) return 400;
        await using var c = await db.Abrir();
        await using var tx = await c.BeginTransactionAsync();
        await using var vaga = Banco.Comando(c, """
            insert into agenda(hora,carga,empresa) values($1,$2,$3) on conflict do nothing
            """,p.Hora,p.Carga,p.Empresa);
        if (await vaga.ExecuteNonQueryAsync() == 0) return 409;
        if (parcial) await tx.CommitAsync();
        await using var uso = Banco.Comando(c, """
            insert into equipamento values(int4range($1,$2,'[)'),$3) on conflict do nothing
            """,p.Hora*60,p.Hora*60+30,p.Carga);
        if (await uso.ExecuteNonQueryAsync() == 0) return 409;
        if (!parcial) await tx.CommitAsync();
        return 201;
    }
    public override void Mapear(WebApplication app, Banco db)
    {
        app.MapPost("/combo",async (Pedido p) => Results.StatusCode(await Marcar(db,p)));
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db = mesa.Db;
        Mesa.Exigir(await mesa.Post("/combo",new { carga="H",empresa="Sol" })==400,
            "reserva conjunta sem hora");
        Mesa.Exigir(await mesa.Post("/combo",new Pedido(11,"M/11","Sol"))==400,
            "identificador inválido no combo");
        await Guindaste.Ocupar(db,660,700,"fora");
        var pedido = new Pedido(11,"M11","Sol");
        var status = await Marcar(db,pedido,risco);
        var painel = await mesa.Http.GetStringAsync("/agenda/11");
        return $"{status},{painel}";
    }
}
```

## Faça a prova

A recusa 409 ocorre nos dois caminhos. Só uma nova consulta ao painel distingue a reversão correta do defeito. A confirmação prematura torna a primeira linha visível mesmo sem guindaste. Esse é um exemplo de decisão arquitetural que um teste restrito ao status HTTP deixaria escapar.

```bash
docker compose run --rm -T dev bash montar aula 10
docker compose run --rm -T dev bash montar erro 10
docker compose run --rm -T dev bash montar aula 10
```

```text
10 OK | 409,livre | alvo 409,livre
10 DIVERGIU | 409,ocupada | alvo 409,livre
10 OK | 409,livre | alvo 409,livre
```

Com o atalho, rode `./m aula 10`, depois `./m erro 10` (saída 42) e novamente `./m aula 10`.

## Agora é com você

Se o dono do guindaste passasse a confirmar só por telefone, como preservar a honestidade do quadro?

## Uma forma de conferir

Crie um estado aguardando equipamento com prazo, dono da decisão e ação para liberar uma tentativa vencida. Só comunique a reserva definitiva depois de receber a confirmação. Uma resposta tardia precisa consultar a identidade da tentativa para não ressuscitar um compromisso cancelado.

[Comandos, conexões e parâmetros no Npgsql](https://www.npgsql.org/doc/basic-usage.html) · [O que uma compensação consegue desfazer](https://learn.microsoft.com/pt-br/azure/architecture/patterns/compensating-transaction)

---

[O segundo clique da portaria](09%20-%20O%20segundo%20clique%20da%20portaria.md) · [Sumário](Sum%C3%A1rio.md) · [O que aconteceu entre a entrada e a saída](11%20-%20O%20que%20aconteceu%20entre%20a%20entrada%20e%20a%20sa%C3%ADda.md)
