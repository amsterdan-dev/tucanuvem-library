# 2. Dois nomes no quadro

Bruno recebe a carga A2. Enquanto ainda está ao telefone, a colega da outra mesa atende B2 para as mesmas duas horas da manhã. Os dois viram o espaço vazio. Onde deve ficar a última palavra?

Consultar e depois gravar deixa um intervalo em que os dois podem agir. Podemos organizar a fila diante de um único atendente, mas uma segunda instância da aplicação desconheceria essa fila. O banco já recebe as duas escritas. Transformar a disputa em uma restrição lá concentra a decisão num ponto comum.

Bruno pode receber um pedido para a meia-noite ou um pedido que veio sem horário. Por telefone a diferença é óbvia. No JSON, compare `{"hora":0,"carga":"A-0","empresa":"Sol"}` com `{"carga":"A-0","empresa":"Sol"}`. Se aceitarmos o valor padrão de um inteiro, o pedido incompleto pode ocupar a vaga da meia-noite. Que resposta você daria a quem enviou o segundo? O nome da empresa também tem um limite de representação. O caractere de código zero (`\0` no C#) cabe em uma string do programa, mas não em uma coluna `text` do PostgreSQL. O pedido o recusa antes de tentar gravar. Uma letra O ou o algarismo 0 continuam válidos.

`MapPost` associa o pedido HTTP a uma função. O ASP.NET Core precisa montar um `Pedido` antes de chamá-la. No registro de C#, `[property: JsonRequired]` torna obrigatória a presença de `hora` no JSON. A leitura do segundo pedido falha ali com 400. Já o número 24 chega à nossa regra, mas está fora do dia e também recebe 400. Esse detalhe separa a validação do formato da decisão sobre a agenda.

O código da carga aparecerá em endereços como `/historico/A-0`. Uma barra em `A/0` dividia a consulta em dois pedaços. Para este cais, o emissor aceita usar de 1 a 64 caracteres, entre letras sem acento de A a Z, maiúsculas ou minúsculas, dígitos, hífen e sublinhado. Respeitamos a grafia. Se o parceiro precisar de barras, combine outra forma de consulta antes de aceitar os identificadores.

No banco, `on conflict do nothing` transforma uma colisão de unicidade em zero linhas afetadas. Uma linha dá 201 e o endereço do quadro. Zero dá 409. Hora ocupada e carga repetida têm a mesma resposta. A validação do pedido não precisa adivinhar se outro atendente está prestes a gravar.

### Arquivo `aulas/02Reserva.cs`

```csharp
using System.Text.Json.Serialization;

public record Pedido([property: JsonRequired] int Hora, string Carga, string Empresa)
{
    public static bool CodigoValido(string? codigo) =>
        codigo is { Length: >= 1 and <= 64 } &&
        codigo.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');

    public bool Valido() => Hora is >= 0 and <= 23 &&
        CodigoValido(Carga) && !string.IsNullOrWhiteSpace(Empresa) &&
        !Empresa.Contains('\0');
}

public sealed class Reserva() : Etapa(2, "201,409", "201,201")
{
    public override void Mapear(WebApplication app, Banco db)
    {
        app.MapPost("/reservas", async Task<IResult> (Pedido p) =>
        {
            if (!p.Valido()) return Results.BadRequest();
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
        Mesa.Exigir(await mesa.Post("/reservas",new { carga="SEM",empresa="Sol" }) == 400,
            "a hora ausente virou meia-noite");
        Mesa.Exigir(await mesa.Post("/reservas",new Pedido(0,"A/2","Sol")) == 400,
            "código não cabe em um segmento da URL");
        Mesa.Exigir(await mesa.Post("/reservas",new Pedido(0,"A-0","Sol")) == 201,
            "meia-noite informada é válida");
        var um = await mesa.Post("/reservas", new Pedido(2, "A2", "Sol"));
        var dois = await mesa.Post("/reservas", new Pedido(risco ? 3 : 2, "B2", "Lua"));
        return $"{um},{dois}";
    }
}
```

## Faça a prova

As três chamadas de `Mesa.Exigir` acontecem antes da dupla que aparece no terminal. Exigimos 400, 400 e 201. Uma hora ausente não pode reservar a meia-noite, e o código com barra também precisa ser recusado. O terceiro pedido confirma que a hora zero explícita continua livre para um código válido. O teste para na primeira premissa falsa.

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

[Propriedades obrigatórias no System.Text.Json](https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/required-properties)

---

[A hora que ainda está livre](01%20-%20A%20hora%20que%20ainda%20est%C3%A1%20livre.md) · [Sumário](Sum%C3%A1rio.md) · [Dezesseis atendentes](03%20-%20Dezesseis%20atendentes.md)
