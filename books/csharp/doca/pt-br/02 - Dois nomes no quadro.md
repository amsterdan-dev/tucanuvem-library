# 2. Dois nomes no quadro

Bruno recebe a carga A2. Enquanto ainda está ao telefone, a colega da outra mesa atende B2 para as mesmas duas horas da manhã. Os dois viram o espaço vazio. Onde deve ficar a última palavra?

Consultar e depois gravar deixa um intervalo em que os dois podem agir. Podemos organizar a fila diante de um único atendente, mas uma segunda instância da aplicação desconheceria essa fila. O banco já recebe as duas escritas. Transformar a disputa em uma restrição lá concentra a decisão num ponto comum.

O corpo JSON vira `Pedido`. `MapPost` associa o verbo de criação a uma função. Descartamos dados vazios antes da escrita. No banco, `on conflict do nothing` traduz uma colisão de unicidade em zero linhas afetadas. Uma linha dá 201 e o endereço do quadro. Zero dá 409. Duas causas diferentes chegam ao mesmo status, hora ocupada ou carga repetida.

### Arquivo `aulas/02Reserva.cs`

```csharp
public record Pedido(int Hora, string Carga, string Empresa);

public sealed class Reserva() : Etapa(2, "201,409", "201,201")
{
    public override void Mapear(WebApplication app, Banco db)
    {
        app.MapPost("/reservas", async Task<IResult> (Pedido p) =>
        {
            if (p.Hora is < 0 or > 23 || string.IsNullOrWhiteSpace(p.Carga)
                || string.IsNullOrWhiteSpace(p.Empresa)) return Results.BadRequest();
            return await Gravar(db, p) == 1
                ? Results.Created($"/agenda/{p.Hora}", p) : Results.Conflict();
        });
    }

    internal static Task<int> Gravar(Banco db, Pedido p) => db.Mudar("""
        insert into agenda(hora,carga,empresa) values($1,$2,$3)
        on conflict do nothing
        """, p.Hora, p.Carga, p.Empresa);

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var um = await mesa.Post("/reservas", new Pedido(2, "A2", "Sol"));
        var dois = await mesa.Post("/reservas", new Pedido(risco ? 3 : 2, "B2", "Lua"));
        return $"{um},{dois}";
    }
}
```

## Faça a prova

A primeira tentativa usa duas cargas na hora 2. Na contraprova mudamos só a segunda para a hora 3. Se continuasse aparecendo conflito, procure outro dado que as tentativas compartilham. A contraprova é um pedido legítimo que deixa de testar a disputa. A dupla de respostas só tem sentido junto com os pedidos que a produziram.

```bash
docker compose run --rm -T dev bash montar aula 02
docker compose run --rm -T dev bash montar erro 02
docker compose run --rm -T dev bash montar aula 02
```

```text
02 OK | 201,409 | alvo 201,409
02 DIVERGIU | 201,201 | alvo 201,409
02 OK | 201,409 | alvo 201,409
```

Com o atalho, rode `./m aula 02`, depois `./m erro 02` (saída 42) e novamente `./m aula 02`.

## Agora é com você

Em uma cópia, troque o segundo pedido dentro de `Medir` por `new Pedido(3, "A2", "Lua")` e rode `./m aula 02`. As duas tentativas devem ocorrer na mesma execução porque cada teste abre um esquema vazio. Restaure o arquivo depois. Como distinguir essa falha da validação de um nome em branco?

## Uma forma de conferir

A carga já existe. A restrição de unicidade barra a segunda gravação com 409. Um nome em branco recebe 400 antes do SQL. Para dar diagnósticos separados aos dois conflitos precisamos buscar o fato que já existe, sem prometer que ainda estará lá na próxima tentativa.

[Conflitos de inserção no PostgreSQL](https://www.postgresql.org/docs/18/sql-insert.html)

---

[A hora que ainda está livre](01%20-%20A%20hora%20que%20ainda%20est%C3%A1%20livre.md) · [Sumário](Sum%C3%A1rio.md) · [Dezesseis atendentes](03%20-%20Dezesseis%20atendentes.md)
