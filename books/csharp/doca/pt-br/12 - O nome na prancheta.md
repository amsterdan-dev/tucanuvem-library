# 12. O nome na prancheta

Ana apresenta o número de uma carga que está na lista de Lia. O número está certo. A pessoa é outra. Que informação a portaria precisa comparar antes de liberar o pátio?

A escala de motoristas pertence à portaria. Copiar o nome em cada tabela de cobrança facilitaria uma consulta e multiplicaria lugares onde dado pessoal pode ficar antigo. Usaremos uma associação própria. A chave estrangeira exige uma reserva existente. Uma chave primária na carga admite uma única indicação por vez.

A prova cadastra Lia por SQL porque estamos simulando a escala de uma equipe externa. A rota compara os dois dados e só então solicita a entrada. Essa comparação verifica a indicação, sem provar a identidade de quem fala. Em operação real use uma identificação verificada e um código estável para tratar homônimos.

### Arquivo `aulas/12Credencial.cs`

```csharp
public record Chegada(string Carga, string Nome);

public sealed class Credencial() : Etapa(12, "403,204", "204,409")
{
    public override string Sql => """
        create table if not exists condutor(
            carga text primary key references agenda(carga), nome text not null)
        """;
    public override void Mapear(WebApplication app, Banco db)
    {
        app.MapPost("/entrada", async (Chegada c) =>
        {
            if (string.IsNullOrWhiteSpace(c.Carga) || string.IsNullOrWhiteSpace(c.Nome))
                return Results.StatusCode(400);
            var ok = await db.Ler("select 1 from condutor where carga=$1 and nome=$2", c.Carga,c.Nome);
            return Results.StatusCode(ok == "1"
                ? await Portaria.Mover(db,new Movimento(c.Carga,1,"patio")) : 403);
        });
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db = mesa.Db;
        await Reenvio.Reservar(db,new Pedido(13,"H13","Mar"));
        await db.Mudar("insert into condutor values('H13','Lia')");
        var a = await mesa.Post("/entrada",new Chegada("H13",risco ? "Lia" : "Ana"));
        var b = await mesa.Post("/entrada",new Chegada("H13","Lia"));
        return $"{a},{b}";
    }
}
```

## Na bancada

Ana recebe 403 e a versão permanece 1. Lia ainda pode entrar. Se Lia for a primeira, a segunda tentativa encontra o pátio já ocupado por ela. A resposta é 409. A leitura da indicação e a mudança de estado estão separadas. Se permitirmos trocar a indicação nesse intervalo, falta defender a ligação no instante da escrita.

```bash
docker compose run --rm -T dev bash montar aula 12
docker compose run --rm -T dev bash montar erro 12
docker compose run --rm -T dev bash montar aula 12
```

```text
12 OK | 403,204 | alvo 403,204
12 DIVERGIU | 204,409 | alvo 403,204
12 OK | 403,204 | alvo 403,204
```

Com o atalho, rode `./m aula 12`, depois `./m erro 12` (saída 42) e novamente `./m aula 12`.

## Agora é com você

O que muda se a transportadora enviar uma lista com dois substitutos autorizados?

## Uma forma de conferir

A chave pode passar a usar carga e identificador da pessoa. O vínculo de entrada efetiva continua único e deve registrar quem entrou. Se uma revogação precisa valer imediatamente, faça a verificação no mesmo compromisso de escrita com coordenação sobre o vínculo.

[O que outra transação consegue ver](https://www.postgresql.org/docs/18/transaction-iso.html) · [Filtros de endpoints no ASP.NET Core](https://learn.microsoft.com/pt-br/aspnet/core/fundamentals/minimal-apis/min-api-filters?view=aspnetcore-10.0)

---

[O que aconteceu entre a entrada e a saída](11%20-%20O%20que%20aconteceu%20entre%20a%20entrada%20e%20a%20sa%C3%ADda.md) · [Sumário](Sum%C3%A1rio.md) · [Quantos caminhões estão lá dentro](13%20-%20Quantos%20caminh%C3%B5es%20est%C3%A3o%20l%C3%A1%20dentro.md)
