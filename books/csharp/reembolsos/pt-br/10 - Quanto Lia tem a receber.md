# 10. Quanto Lia tem a receber

— Consigo uma lista só com meus reembolsos? — pergunta Lia.

Paulo abre o depurador em `Solicitar`. Onde se encaixaria a consulta? Teria de criar uma `Despesa` para cada linha? E se, para descobrir o valor, alguém chamasse `Reembolsar`?

## Comece pela pergunta da tela

Para a 43 lançada pelo arquivo e a 41 pelo celular, desenhe o resultado em ordem crescente de código. Inclua também a despesa 42 de Rui no banco. A tela de Lia deve continuar mostrando dois itens. A consulta pede código, valor lançado e origem conhecida. O titular serve ao filtro e não precisa sair na resposta.

**Arquivo `src/Infra/Extrato.cs`**

```csharp
namespace Infra;

public sealed record LinhaExtrato(int Codigo, int Centavos, string? Canal);

public sealed class Extrato(Banco banco)
{
    public IReadOnlyList<LinhaExtrato> Listar(string pessoa)
    {
        using var db = banco.Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            SELECT p.codigo, p.centavos, a.canal
            FROM pagamentos p JOIN despesas d ON d.codigo=p.codigo
            LEFT JOIN auditoria a ON a.codigo=p.codigo
            WHERE d.titular=$pessoa
            ORDER BY p.codigo
            """;
        cmd.Parameters.AddWithValue("$pessoa", pessoa);
        using var linhas = cmd.ExecuteReader();
        var itens = new List<LinhaExtrato>();
        while (linhas.Read())
            itens.Add(new(linhas.GetInt32(0), linhas.GetInt32(1),
                linhas.IsDBNull(2) ? null : linhas.GetString(2)));
        return itens;
    }
}
```

A consulta começa em `pagamentos`. A junção com `despesas` restringe a leitura ao titular. O valor sai do lançamento confirmado. `LEFT JOIN` conserva pagamentos antigos que ficaram sem carimbo. `null` significa origem desconhecida. Atribuir “Http” a toda operação antiga inventaria um dado.

**Em `src/Api/Program.cs`, substitua**

```csharp
builder.Services.AddScoped<IRegistro, Registro>();
builder.Services.AddScoped<Solicitar>();
var app = builder.Build();
app.Services.GetRequiredService<Banco>();
```

**Por**

```csharp
builder.Services.AddScoped<IRegistro, Registro>();
builder.Services.AddScoped<Solicitar>();
builder.Services.AddScoped<Extrato>();
var app = builder.Build();
app.Services.GetRequiredService<Banco>();
```

**Em `src/Api/Program.cs`, substitua**

```csharp
app.MapPost("/despesas/{codigo:int}/reembolsos", (int codigo, HttpRequest req, Solicitar caso) =>
{
    var pessoa = req.Headers["X-Operador"].ToString();
    if (pessoa is not ("lia" or "rui")) return Results.Unauthorized();
    var resposta = caso.Executar(codigo, pessoa, Canal.Http);
    return resposta.Situacao switch
```

**Por**

```csharp
app.MapPost("/despesas/{codigo:int}/reembolsos", (int codigo, HttpRequest req, Solicitar caso) =>
{
    var pessoa = Identificar(req);
    if (pessoa is null) return Results.Unauthorized();
    var resposta = caso.Executar(codigo, pessoa, Canal.Http);
    return resposta.Situacao switch
```

**Em `src/Api/Program.cs`, substitua**

```csharp
});

app.Run();

public partial class Program;
```

**Por**

```csharp
});

app.MapGet("/meus-reembolsos", (HttpRequest req, Extrato extrato) =>
{
    var pessoa = Identificar(req);
    return pessoa is null ? Results.Unauthorized() : Results.Ok(extrato.Listar(pessoa));
});

app.Run();

static string? Identificar(HttpRequest req)
{
    var nome = req.Headers["X-Operador"].ToString();
    return nome is "lia" or "rui" ? nome : null;
}

public partial class Program;
```

Agora dois endpoints precisam identificar a pessoa. Extraímos `Identificar` na borda HTTP. Não há parâmetro de consulta para escolher outro titular. O SQL recebe a identidade obtida nessa borda, ainda simulada para a aula.

## Compare os caminhos

```text
POST → Solicitar → Despesa.Reembolsar
       Solicitar ← lançamento aprovado pela despesa
       Solicitar → tentativa de gravação e auditoria
GET  → Extrato   → consulta filtrada → linhas para a tela
```

O desenho resume responsabilidades. Na execução, `Solicitar` chama a entidade e pede a gravação à porta. A entidade não conhece o banco.

A escrita decide algo que precisa ser verdadeiro no fim da operação. A leitura monta uma representação. Aqui aceitamos que o endpoint de consulta conheça a classe de infraestrutura e seu formato. Isso aproxima o SQL da necessidade da tela e também acopla o contrato HTTP a `LinhaExtrato`. Se outra equipe começar a consumir o mesmo contrato, vale considerar uma resposta própria na API.

Separar os modelos de comando e de consulta aproxima o desenho de [CQRS, na descrição de Martin Fowler](https://martinfowler.com/bliki/CQRS.html). Os dois caminhos leem o mesmo arquivo e a consulta não depende de atualização assíncrona. Um banco adicional, uma fila e uma biblioteca mediadora seriam decisões independentes. Para uma tela que mostra apenas um cadastro trivial, até essa separação pode ser mais trabalho do que benefício.

Para o caso antigo, prepare uma divergência só no banco descartável do teste. A ficha da corrida diz 4.280 centavos e o lançamento antigo diz 4.200. Paulo vai investigar os 80 centavos que faltaram. Se o extrato buscar o valor na ficha, ele esconderá justamente a diferença que Paulo procura. O teste monta esse passado diretamente no banco para verificar a leitura. Os pedidos novos continuam obedecendo à regra de pagamento.

**Arquivo `tests/Checks/ExtratoTests.cs`**

```csharp
using System.Net;
using System.Net.Http.Json;
using Aplicacao.Solicitacoes;
using Infra;
using Xunit;

public class ExtratoTests
{
    [Fact]
    public async Task FiltraEOrdenaPorTitular()
    {
        using var host = new Cenario();
        using var http = host.Cliente();
        var caso = new Solicitar(new Registro(host.Banco));
        caso.Executar(43, "lia", Canal.Arquivo);
        caso.Executar(42, "rui", Canal.Http);
        using var r = await http.PostAsync("/despesas/41/reembolsos", null,
            TestContext.Current.CancellationToken);
        r.EnsureSuccessStatusCode();
        var itens = await http.GetFromJsonAsync<LinhaExtrato[]>("/meus-reembolsos",
            TestContext.Current.CancellationToken);
        Assert.Equal(new[] { new LinhaExtrato(41, 4280, "Http"),
            new LinhaExtrato(43, 870, "Arquivo") }, itens);
        using var rui = host.Cliente("rui");
        var outros = await rui.GetFromJsonAsync<LinhaExtrato[]>("/meus-reembolsos",
            TestContext.Current.CancellationToken);
        Assert.Equal(new[] { new LinhaExtrato(42, 15500, "Http") }, outros);
    }

    [Fact]
    public async Task SemOperadorNaoHaConsulta()
    {
        using var host = new Cenario();
        using var http = host.CreateClient();
        using var r = await http.GetAsync("/meus-reembolsos", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
    }

    [Fact]
    public void PagamentoAnteriorAAuditoriaContinuaVisivel()
    {
        using var host = new Cenario();
        var banco = host.Banco;
        using var db = banco.Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "INSERT INTO pagamentos VALUES (41, 4200)";
        cmd.ExecuteNonQuery();
        var consulta = new Extrato(banco);
        Assert.Equal(new LinhaExtrato(41, 4200, null), Assert.Single(consulta.Listar("lia")));
        Assert.Empty(consulta.Listar("rui"));
    }
}
```

```bash
# Máquina
./m only ExtratoTests
./m test
```

São três casos novos e 51 no total. A primeira história mistura operadores, canais e ordem de chegada. Verifique os valores e a sequência. Uma lista de dois elementos ainda estaria errada se um deles pertencesse a Rui.

## Uma origem desconhecida vale zero?

Reconstrua o extrato de Lia supondo que a 41 foi paga no capítulo 7 e a 43 no 8, por arquivo. Desenhe as duas linhas em ordem de código. Agora retire a palavra `LEFT` da junção com a auditoria e rode `./m only ExtratoTests`. Quanto desaparece no desenho? E no banco temporário de `PagamentoAnteriorAAuditoriaContinuaVisivel`, qual é o valor do pagamento antigo?

**Conferência.** No teste, o pagamento antigo é de R$ 42,00. A despesa original de R$ 42,80 tem outro valor de propósito. Trocar a origem dos centavos precisa ficar visível.

No desenho, antes da mudança, a 41 traz 4.280 centavos sem origem conhecida e a 43 traz 870 com `Arquivo`. Com a junção interna a 41 desaparece. A tela passa a mostrar só R$ 8,70 dos R$ 51,50 devidos. Se você preservou o volume em que **ambas** foram pagas no 7, as duas origens serão desconhecidas e a junção interna perderá as duas linhas. Restaure `LEFT JOIN` e confira os testes.

**A seguir** · [11. A segunda via](11%20-%20A%20segunda%20via.md)
