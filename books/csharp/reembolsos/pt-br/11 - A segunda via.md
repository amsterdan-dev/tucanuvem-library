# 11. A segunda via

Lia precisa anexar um comprovante à prestação de contas. Paulo sugere chamar o POST de novo e imprimir o resultado.

O que esse POST devolve depois do primeiro sucesso? E se Lia quiser baixar três cópias na mesma tarde?

## Descubra duas razões para mudar

A primeira pergunta é quem pode obter o comprovante. A segunda é como o comprovante deve ser apresentado. A política de acesso pode mudar sem que Paulo redesenhe o papel. O financeiro já anunciou que vai rever a forma de escrever o valor. Esse é o motivo concreto para isolar o emissor.

`Emitir` recebe uma fonte que só devolve um lançamento confirmado do titular e um emissor que transforma o lançamento em texto. Uma resposta vazia impede até a chamada ao formatador. A operação é de leitura e não dispara uma nova solicitação.

**Arquivo `src/Aplicacao/Comprovantes/Emitir.cs`**

```csharp
using Dominio;

namespace Aplicacao.Comprovantes;

public interface IFonte
{
    Lancamento? DoTitular(int codigo, string pessoa);
}

public interface IEmissor
{
    string Formatar(Lancamento item);
}

public sealed class Emitir(IFonte fonte, IEmissor emissor)
{
    public string? Executar(int codigo, string pessoa)
    {
        var pago = fonte.DoTitular(codigo, pessoa);
        return pago is null ? null : emissor.Formatar(pago);
    }
}
```

O contrato `IFonte` impede que uma consulta por código esqueça de **receber** a pessoa. Ele não prova que o adaptador vai **usar** a pessoa. É preciso testar a consulta com o cadastro de outra pessoa.

**Arquivo `src/Infra/Pagamentos.cs`**

```csharp
using Aplicacao.Comprovantes;
using Dominio;

namespace Infra;

public sealed class Pagamentos(Banco banco) : IFonte
{
    public Lancamento? DoTitular(int codigo, string pessoa)
    {
        using var db = banco.Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            SELECT p.centavos FROM pagamentos p
            JOIN despesas d ON d.codigo=p.codigo
            WHERE p.codigo=$id AND d.titular=$pessoa
            """;
        cmd.Parameters.AddWithValue("$id", codigo);
        cmd.Parameters.AddWithValue("$pessoa", pessoa);
        return cmd.ExecuteScalar() is long valor
            ? new Lancamento(codigo, checked((int)valor)) : null;
    }
}
```

**Arquivo `src/Infra/Simples.cs`**

```csharp
using Aplicacao.Comprovantes;
using Dominio;

namespace Infra;

public sealed class Simples : IEmissor
{
    public string Formatar(Lancamento item) =>
        $"Despesa {item.Codigo} | {item.Centavos} centavos";
}
```

Na primeira versão o recibo diz “Despesa 41 | 4280 centavos”. A porta pede texto e o endpoint define o tipo de conteúdo. Um futuro PDF exigiria rever esse contrato. Uma porta pequena deixa explícito o limite da troca que estamos comprando.

**Em `src/Api/Program.cs`, substitua**

```csharp
using Aplicacao.Solicitacoes;
using Infra;
```

**Por**

```csharp
using Aplicacao.Comprovantes;
using Aplicacao.Solicitacoes;
using Infra;
```

**Em `src/Api/Program.cs`, substitua**

```csharp
builder.Services.AddScoped<Solicitar>();
builder.Services.AddScoped<Extrato>();
var app = builder.Build();
app.Services.GetRequiredService<Banco>();
```

**Por**

```csharp
builder.Services.AddScoped<Solicitar>();
builder.Services.AddScoped<Extrato>();
builder.Services.AddScoped<IFonte, Pagamentos>();
builder.Services.AddSingleton<IEmissor, Simples>();
builder.Services.AddScoped<Emitir>();
var app = builder.Build();
app.Services.GetRequiredService<Banco>();
```

**Em `src/Api/Program.cs`, substitua**

```csharp
});

app.Run();

```

**Por**

```csharp
});

app.MapGet("/meus-reembolsos/{codigo:int}/comprovante", (int codigo, HttpRequest req, Emitir emitir) =>
{
    var pessoa = Identificar(req);
    if (pessoa is null) return Results.Unauthorized();
    var texto = emitir.Executar(codigo, pessoa);
    return texto is null ? Results.NotFound() : Results.Text(texto, "text/plain");
});

app.Run();

```

O emissor pode ser compartilhado porque não guarda informação de uma requisição para outra. `Emitir` e a fonte são resolvidos por escopo. A ausência de um comprovante acessível produz 404, tanto para uma despesa alheia quanto para uma ainda em aberto. O POST do capítulo 4 tomou uma decisão diferente sobre revelar a existência do cadastro.

## Duas cópias do recibo errado

Lia já recebeu pela corrida de R$ 42,80 e pela despesa de R$ 8,70. Ela pede duas vezes o comprovante da corrida. O teste compara os dois textos e confirma que são iguais. Você aceitaria a entrega?

Prepare uma demonstração que convença Paulo. Ele quer o valor certo no papel e quer ter certeza de que baixar o recibo preservou os lançamentos que já estavam no extrato.

**Pista opcional.** E se o programa imprimisse o número pedido no alto do comprovante e sempre escolhesse o menor valor da pessoa?

## Verifique o que não aconteceu

Repita a experiência da ficha antiga com Rui em outro banco de teste. Para o mesmo código 42, grave um lançamento de R$ 150,00 e deixe R$ 155,00 no cadastro. O recibo precisa mostrar o que foi lançado. Em uma bancada separada, deixe o próprio programa registrar a despesa de Rui e espere os R$ 155,00 devidos. Em ambas, a segunda via pertence a Rui.

**Arquivo `tests/Checks/EmitirTests.cs`**

```csharp
using System.Net;
using Aplicacao.Comprovantes;
using Aplicacao.Solicitacoes;
using Dominio;
using Infra;
using Xunit;

public class EmitirTests
{
    private sealed class Espiao : IEmissor
    {
        public int Chamadas { get; private set; }

        public string Formatar(Lancamento item)
        {
            Chamadas++;
            return $"teste-{item.Centavos}";
        }
    }

    [Theory]
    [InlineData("rui", 41)]
    [InlineData("lia", 43)]
    [InlineData("lia", 999)]
    public void SemPagamentoProprioNaoEmite(string nome, int codigo)
    {
        using var host = new Cenario();
        new Solicitar(new Registro(host.Banco)).Executar(41, "lia");
        var espiao = new Espiao();
        var emitir = new Emitir(new Pagamentos(host.Banco), espiao);
        Assert.Null(emitir.Executar(codigo, nome));
        Assert.Equal(0, espiao.Chamadas);
    }

    [Fact]
    public void FormataSomenteOConfirmado()
    {
        using var host = new Cenario();
        new Solicitar(new Registro(host.Banco)).Executar(41, "lia");
        var fonte = new Pagamentos(host.Banco);
        var espiao = new Espiao();
        Assert.Equal("teste-4280", new Emitir(fonte, espiao).Executar(41, "lia"));
        Assert.Equal(1, espiao.Chamadas);
        var simples = new Emitir(fonte, new Simples());
        Assert.Equal("Despesa 41 | 4280 centavos", simples.Executar(41, "lia"));
    }

    [Fact]
    public async Task BaixaSemPagarDeNovo()
    {
        using var host = new Cenario();
        using var http = host.Cliente();
        using var outro = host.Cliente("rui");
        var ct = TestContext.Current.CancellationToken;
        using var r = await http.PostAsync("/despesas/41/reembolsos", null, ct);
        r.EnsureSuccessStatusCode();
        const string url = "/meus-reembolsos/41/comprovante";
        using var negado = await outro.GetAsync(url, ct);
        Assert.Equal(HttpStatusCode.NotFound, negado.StatusCode);
        var texto = await http.GetStringAsync(url, ct);
        Assert.Contains("Despesa 41", texto);
        Assert.Equal(texto, await http.GetStringAsync(url, ct));
        Assert.Single(new Extrato(host.Banco).Listar("lia"));
        using var pago = await outro.PostAsync("/despesas/42/reembolsos", null, ct);
        pago.EnsureSuccessStatusCode();
        const string deRui = "/meus-reembolsos/42/comprovante";
        using var semAcesso = await http.GetAsync(deRui, ct);
        Assert.Equal(HttpStatusCode.NotFound, semAcesso.StatusCode);
        Assert.Equal("Despesa 42 | 15500 centavos", await outro.GetStringAsync(deRui, ct));
        using var tentativa = await outro.PostAsync("/despesas/42/reembolsos", null, ct);
        Assert.Equal(HttpStatusCode.Conflict, tentativa.StatusCode);
        Assert.Equal(new LinhaExtrato(42, 15500, "Http"),
            Assert.Single(new Extrato(host.Banco).Listar("rui")));
    }

    [Fact]
    public void DoisValores()
    {
        using var host = new Cenario();
        var banco = host.Banco;
        var caso = new Solicitar(new Registro(banco));
        Assert.Equal(Situacao.Registrado, caso.Executar(43, "lia", Canal.Arquivo).Situacao);
        Assert.Equal(Situacao.Registrado, caso.Executar(41, "lia", Canal.Http).Situacao);
        var extrato = new Extrato(banco);
        var antes = extrato.Listar("lia").ToArray();
        Assert.Equal(new LinhaExtrato[] {
            new(41, 4280, "Http"), new(43, 870, "Arquivo")
        }, antes);
        var recibo = new Emitir(new Pagamentos(banco), new Simples());
        Assert.Equal("Despesa 41 | 4280 centavos", recibo.Executar(41, "lia"));
        Assert.Equal("Despesa 43 | 870 centavos", recibo.Executar(43, "lia"));
        Assert.Equal("Despesa 41 | 4280 centavos", recibo.Executar(41, "lia"));
        Assert.Null(recibo.Executar(41, "rui"));
        Assert.Equal(antes, extrato.Listar("lia").ToArray());

        using var db = banco.Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "INSERT INTO pagamentos VALUES (42, 15000)";
        cmd.ExecuteNonQuery();
        Assert.Equal("Despesa 42 | 15000 centavos", recibo.Executar(42, "rui"));
        Assert.Null(recibo.Executar(42, "lia"));
    }
}
```

```bash
# Máquina
./m only EmitirTests
./m test
```

Seis casos novos, 56 ao todo. O espião conta chamadas. Para as três entradas sem pagamento próprio, o contador precisa ficar em zero. Na leitura autorizada, o mesmo caso de uso trabalha com dois emissores. O teste HTTP baixa a segunda via duas vezes e volta ao extrato para conferir que o lançamento continua único.

**Confira sua demonstração.** `DoisValores` guarda o extrato e pede a 41, a 43 e a 41 de novo. Os valores têm de ser 4.280, 870 e 4.280 centavos, nessa ordem. Escolher sempre o menor valor produziria duas cópias idênticas da 41, ambas erradas. Rui continua sem acesso. Conferir o extrato inteiro ao final revela uma troca de valores que uma contagem deixaria passar. Para saber se houve uma tentativa de escrita desfeita, teríamos de observar a tentativa em si.

## Exercício · Um parâmetro decorativo

Em `Pagamentos`, substitua `AND d.titular=$pessoa` por `AND $pessoa IS NOT NULL`. Os parâmetros do método continuam iguais. Qual exemplo prova que o acesso mudou?

**Resposta comentada.** A chamada de Rui para a 41 de Lia passa a devolver um pagamento. `SemPagamentoProprioNaoEmite` encontra texto onde esperava ausência e a proteção pela API também falha. Uma assinatura bem desenhada ajuda a expressar a obrigação. O teste com duas pessoas verifica seu cumprimento. Restaure a igualdade antes de trocar o formato.

**A seguir** · [12. Quanto custa mudar um recibo](12%20-%20Quanto%20custa%20mudar%20um%20recibo.md)
