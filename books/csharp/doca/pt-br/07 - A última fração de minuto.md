# 7. A última fração de minuto

O guindaste trabalha das 1h às 1h30. A equipe seguinte pede para começar às 1h30 em ponto. Uma equipe apressada quer começar às 1h29. Onde fica a fronteira?

Uma chave única no início do trabalho permitiria 1h29. Reservar cada minuto em uma linha tornaria a duração parte do volume de escritas. Um intervalo representa o conjunto de minutos. Incluímos o início e excluímos o fim, de modo que 90 pertence apenas à próxima reserva.

`int4range` recebe inteiros e os sinais dos limites. `&&` pergunta se dois conjuntos têm interseção. A restrição de exclusão usa um índice GiST para recusar essa situação entre linhas. A validação da rota limita a janela ao dia. A função interna assume parâmetros já validados. Ainda há um único equipamento, sem coluna de identidade.

Existe ainda a pergunta sobre quem pode pedir o equipamento. O cais permite agendar apenas o guindaste. Sem ficha na agenda, esse uso avulso é válido. Se a ficha existe, os estados `cancelada` e `saiu` encerram o atendimento. O capítulo seguinte vai explicar como se chega a eles.

Na instrução SQL, `with ficha` dá nome à consulta que procura a carga e `for update` trava a linha encontrada até o fim da transação. A inserção usa o resultado dessa consulta. Se a ficha já estiver encerrada, nada será inserido. Travar uma linha existente não bloqueia uma ficha que ainda não nasceu. As restrições sobre o intervalo e a carga continuam no banco. Se o cais proibir usos avulsos, também precisaremos exigir a existência de uma reserva.

### Arquivo `aulas/07Guindaste.cs`

```csharp
using System.Text.Json.Serialization;

public record Uso([property: JsonRequired] int Inicio, [property: JsonRequired] int Fim, string Carga);

public sealed class Guindaste() : Etapa(7, "1,0,1", "1,1,0")
{
    public override string Sql => """
        create table if not exists equipamento(
            uso int4range not null check(not isempty(uso)),
            carga text unique not null, exclude using gist(uso with &&))
        """;

    public static Task<int> Ocupar(Banco db, int inicio, int fim, string carga) =>
        db.Mudar("""
            with ficha as (
                select estado from agenda where carga=$3 for update
            )
            insert into equipamento
            select int4range($1,$2,'[)'),$3
            where not exists (select from ficha where estado in ('cancelada','saiu'))
            on conflict do nothing
            """, inicio, fim, carga);

    public override void Mapear(WebApplication app, Banco db)
    {
        app.MapPost("/guindaste", async Task<IResult> (Uso u) =>
        {
            if (u.Inicio < 0 || u.Fim > 1440 || u.Inicio >= u.Fim ||
                !Pedido.CodigoValido(u.Carga)) return Results.BadRequest();
            return Results.StatusCode(await Ocupar(db,u.Inicio,u.Fim,u.Carga) == 1 ? 201 : 409);
        });
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        Mesa.Exigir(await mesa.Post("/guindaste",new { fim=60,carga="G0" })==400,
            "faltou o início do uso");
        var a = await Ocupar(mesa.Db, 60, 90, "G1");
        var b = await Ocupar(mesa.Db, risco ? 90 : 89, 95, "G2");
        var c = await Ocupar(mesa.Db, 90, 110, "G3");
        return $"{a},{b},{c}";
    }
}
```

## O que observar

Leia 1 como uma linha gravada e 0 como recusa. Primeiro entram os minutos de 60 até antes de 90. O segundo uso tenta tomar de 89 até antes de 95. Se começar em 90, ele entra e barra o terceiro. O resultado final mostra quem chegou primeiro, sem escolher uma prioridade entre clientes.

```bash
docker compose run --rm -T dev bash montar aula 07
docker compose run --rm -T dev bash montar erro 07
docker compose run --rm -T dev bash montar aula 07
```

```text
07 OK | 1,0,1 | alvo 1,0,1
07 DIVERGIU | 1,1,0 | alvo 1,0,1
07 OK | 1,0,1 | alvo 1,0,1
```

Com o atalho, rode `./m aula 07`, depois `./m erro 07` (saída 42) e novamente `./m aula 07`.

## Agora é com você

Acrescente dez minutos obrigatórios para limpeza. Até que hora um vizinho com início 95 deve esperar?

## Uma forma de conferir

A primeira ocupação física vai até 100, embora o trabalho termine em 90. Registre fim de serviço e fim da indisponibilidade separadamente se o preço não inclui a limpeza. A reserva vizinha pode começar em 100. Considere também o serviço que terminaria no último minuto do dia.

[Intervalos e restrições de exclusão](https://www.postgresql.org/docs/18/rangetypes.html)

---

[O recibo se perdeu na estrada](06%20-%20O%20recibo%20se%20perdeu%20na%20estrada.md) · [Sumário](Sum%C3%A1rio.md) · [Um salto impossível](08%20-%20Um%20salto%20imposs%C3%ADvel.md)
