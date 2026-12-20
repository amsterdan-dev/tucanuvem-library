# 4. Lia consegue pedir a despesa de Rui

Lia copia a URL da despesa 41 e troca o último algarismo por 2. A tela não oferecia esse botão. O servidor recebeu um número válido. O que deve acontecer?

Antes de implementar, separe duas perguntas. Quem fez o pedido? Essa pessoa pode pedir o reembolso daquela despesa? A primeira trata de identidade. A segunda depende da relação entre pessoa e recurso.

## Combine o que cada resposta revela

| Situação | HTTP | O que Paulo aprende |
| --- | ---: | --- |
| Identidade ausente ou desconhecida | 401 | É preciso identificar a pessoa |
| Código não cadastrado | 404 | Não há despesa com esse número |
| Titular diferente | 403 | A pessoa não pode agir sobre a despesa |
| Titular correto e reembolso existente | 409 | O pedido já foi registrado |

Esta política permite inferir que a despesa de outra pessoa existe. Mantenha a identidade de Rui e peça a 41 antes e depois do pagamento de Lia. A resposta é 403 nas duas vezes. Se o programa respondesse 409 por causa do pagamento antes de conferir o titular, Rui descobriria que a despesa já foi paga. É possível ler o titular e o estado do pagamento na mesma consulta. O que importa aqui é qual informação a resposta entrega a Rui. A comparação vale enquanto a identidade se mantiver fixa. Qualquer pessoa pode trocar o cabeçalho da nossa simulação. Em um produto que também precisa ocultar a existência, considere usar uma resposta indistinguível da ausência e reveja as consultas correspondentes.

Vamos comparar o titular dentro do caso de uso, antes de verificar a marca de pagamento. Assim, uma segunda entrada recebe a mesma restrição. A discussão sobre [autorização baseada em recursos no ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/security/authorization/resource-based?view=aspnetcore-10.0) ajuda a entender por que só olhar a rota não resolve a pergunta.

**Em `src/Aplicacao/Solicitacoes/Solicitar.cs`, substitua**

```csharp
}

public enum Situacao { Registrado, Inexistente, Repetido }

public sealed record Resposta(Situacao Situacao, Lancamento? Item = null);
```

**Por**

```csharp
}

public enum Situacao { Registrado, Inexistente, Repetido, Proibido }

public sealed record Resposta(Situacao Situacao, Lancamento? Item = null);
```

**Em `src/Aplicacao/Solicitacoes/Solicitar.cs`, substitua**

```csharp
public sealed class Solicitar(IRegistro registro)
{
    public Resposta Executar(int codigo)
    {
        var despesa = registro.Obter(codigo);
        if (despesa is null) return new(Situacao.Inexistente);

        var item = despesa.Reembolsar();
```

**Por**

```csharp
public sealed class Solicitar(IRegistro registro)
{
    public Resposta Executar(int codigo, string operador)
    {
        var despesa = registro.Obter(codigo);
        if (despesa is null) return new(Situacao.Inexistente);

        if (despesa.Titular != operador) return new(Situacao.Proibido);

        var item = despesa.Reembolsar();
```

## Uma identidade de laboratório

Neste ambiente local, `X-Operador` aceita somente `lia` e `rui`. Qualquer pessoa com acesso à API pode escrever esses nomes. **A simulação não autentica ninguém.** Em uma implantação, obtenha a identidade de um mecanismo de autenticação configurado, valide as credenciais do importador e mantenha a decisão sobre o titular no caso de uso. Não publique esta bancada na internet.

**Em `src/Api/Program.cs`, substitua**

```csharp
var app = builder.Build();

app.MapPost("/despesas/{codigo:int}/reembolsos", (int codigo, Solicitar caso) =>
{
    var resposta = caso.Executar(codigo);
    return resposta.Situacao switch
    {
```

**Por**

```csharp
var app = builder.Build();

app.MapPost("/despesas/{codigo:int}/reembolsos", (int codigo, HttpRequest req, Solicitar caso) =>
{
    var pessoa = req.Headers["X-Operador"].ToString();
    if (pessoa is not ("lia" or "rui")) return Results.Unauthorized();
    var resposta = caso.Executar(codigo, pessoa);
    return resposta.Situacao switch
    {
```

**Em `src/Api/Program.cs`, substitua**

```csharp
        Situacao.Inexistente => Results.NotFound(),
        Situacao.Repetido => Results.Conflict(),
        _ => throw new InvalidOperationException()
    };
```

**Por**

```csharp
        Situacao.Inexistente => Results.NotFound(),
        Situacao.Repetido => Results.Conflict(),
        Situacao.Proibido => Results.StatusCode(403),
        _ => throw new InvalidOperationException()
    };
```

Atualize o cliente de teste para representar Lia por padrão. `CreateClient` continua disponível para exercitar o caminho sem identidade. Os testes diretos precisam dizer quem está pedindo.

**Em `tests/Checks/Cenario.cs`, substitua**

```csharp
public sealed class Cenario : WebApplicationFactory<Program>
{
    public HttpClient Cliente() => CreateClient();
}
```

**Por**

```csharp
public sealed class Cenario : WebApplicationFactory<Program>
{
    public HttpClient Cliente(string pessoa = "lia")
    {
        var http = CreateClient();
        http.DefaultRequestHeaders.Add("X-Operador", pessoa);
        return http;
    }
}
```

**Em `tests/Checks/SolicitarTests.cs`, substitua**

```csharp
    {
        var dados = new Memoria();
        var a = new Solicitar(dados).Executar(codigo);
        var b = new Solicitar(dados).Executar(codigo);
        Assert.Equal(new Resposta(Situacao.Registrado, new Lancamento(codigo, valor)), a);
        Assert.Equal(new Resposta(Situacao.Repetido), b);
```

**Por**

```csharp
    {
        var dados = new Memoria();
        var a = new Solicitar(dados).Executar(codigo, "lia");
        var b = new Solicitar(dados).Executar(codigo, "lia");
        Assert.Equal(new Resposta(Situacao.Registrado, new Lancamento(codigo, valor)), a);
        Assert.Equal(new Resposta(Situacao.Repetido), b);
```

**Em `tests/Checks/SolicitarTests.cs`, substitua**

```csharp
    public void PerdeuNaGravacao()
    {
        var resultado = new Solicitar(new Disputa()).Executar(41);
        Assert.Equal(Situacao.Repetido, resultado.Situacao);
        Assert.Null(resultado.Item);
```

**Por**

```csharp
    public void PerdeuNaGravacao()
    {
        var resultado = new Solicitar(new Disputa()).Executar(41, "lia");
        Assert.Equal(Situacao.Repetido, resultado.Situacao);
        Assert.Null(resultado.Item);
```

**Em `tests/Checks/SolicitarTests.cs`, substitua**

```csharp
    [Fact]
    public void SemCadastroNaoGeraLancamento() =>
        Assert.Equal(Situacao.Inexistente, new Solicitar(new Memoria()).Executar(99).Situacao);
}
```

**Por**

```csharp
    [Fact]
    public void SemCadastroNaoGeraLancamento() =>
        Assert.Equal(Situacao.Inexistente, new Solicitar(new Memoria()).Executar(99, "lia").Situacao);
}
```

Faça a conferência pelas duas pessoas. Lia espera R$ 42,80 na despesa 41. Rui espera R$ 155,00 na 42. Um `200` com a quantia de Lia para Rui ainda seria uma falha. Por isso a coluna final dos exemplos vai conferir os centavos junto com o código. Cada titular tenta receber outra vez. A resposta muda de `200` para `409` só para quem tem direito à despesa.

**Arquivo `tests/Checks/AcessoTests.cs`**

```csharp
using System.Net;
using System.Net.Http.Json;
using Aplicacao.Solicitacoes;
using Dominio;
using Infra;
using Xunit;

public class AcessoTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("visitante")]
    public async Task SemIdentidadeConhecida(string? pessoa)
    {
        using var servidor = new Cenario();
        using var http = pessoa is null ? servidor.CreateClient() : servidor.Cliente(pessoa);
        using var r = await http.PostAsync("/despesas/41/reembolsos", null,
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
    }

    [Theory]
    [InlineData(41, "lia", "rui", 4280)]
    [InlineData(42, "rui", "lia", 15500)]
    public async Task NaoRevelaSeOutraPessoaJaRecebeu(int codigo, string dona, string outra, int valor)
    {
        using var servidor = new Cenario();
        using var a = servidor.Cliente(dona);
        using var b = servidor.Cliente(outra);
        var rota = $"/despesas/{codigo}/reembolsos";
        var ct = TestContext.Current.CancellationToken;
        using var antes = await b.PostAsync(rota, null, ct);
        using var certo = await a.PostAsync(rota, null, ct);
        using var depois = await b.PostAsync(rota, null, ct);
        Assert.Equal(HttpStatusCode.Forbidden, antes.StatusCode);
        Assert.Equal(HttpStatusCode.OK, certo.StatusCode);
        Assert.Equal(new Lancamento(codigo, valor), await certo.Content.ReadFromJsonAsync<Lancamento>(ct));
        using var repetido = await a.PostAsync(rota, null, ct);
        Assert.Equal(HttpStatusCode.Conflict, repetido.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, depois.StatusCode);
    }

    [Fact]
    public void ProtegeMesmoSemHttp()
    {
        var dados = new Memoria();
        var tentativa = new Solicitar(dados).Executar(41, "rui");
        Assert.Equal(Situacao.Proibido, tentativa.Situacao);
        Assert.False(dados.Obter(41)!.Reembolsada);
    }
}
```

```bash
# Máquina
./m only AcessoTests
./m test
```

Confira cinco casos novos e 20 no total. Na teoria das duas pessoas, o pedido indevido aparece antes e depois do correto. Se testássemos só a primeira tentativa, poderíamos deixar o sistema revelar a quitação com um 409 na segunda.

## Exercício · A verificação que ficou na porta errada

Remova a linha que compara `despesa.Titular` e `operador`. Mantenha o filtro de nomes no HTTP. Rode a classe. Imagine agora que o programa de importação chame `Executar` diretamente.

**Resposta comentada.** Rui é um nome conhecido, mas não pode pedir a 41. `ProtegeMesmoSemHttp` demonstra que a chamada direta precisa da regra tanto quanto a API. Restaure a comparação. No arquivo, o conteúdo de uma linha também não poderá escolher a identidade do responsável.

**A seguir** · [5. Uma linha tenta mudar o preço](05%20-%20Uma%20linha%20tenta%20mudar%20o%20pre%C3%A7o.md)
