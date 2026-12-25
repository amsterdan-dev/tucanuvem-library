# 7. Um objeto bem formado pode estar errado

Deixe quatro cartões na mesa. Escreva `{` no primeiro. No segundo, um objeto inteiro com unidade “A4”. No terceiro e no quarto, dez caixas e uma caixa. A mensagem é “Uma caixa com dez resmas de A4. Não sei a gramatura.” Que fiscal pode eliminar cada cartão?

## Um contrato estreito

O primeiro fiscal lê JSON. O segundo conhece as unidades e limites da loja. Só o terceiro consegue comparar com a frase. Reaproveite `Leitura` como objeto de transporte. Deixar preço e autorização fora dele reduz a superfície de erro. A aplicação continua responsável por ignorar propriedades extras.

**Arquivo `src/Resma.Web/Leitura/Sugestao.cs`**

```csharp
public record Sugestao(Leitura? Valor, string Estado)
{
    public static Sugestao Conferir(Leitura? v) => v switch
    {
        null => new(null, "ilegível"),
        { Quantidade: < 1 or > 999 } or
        { Unidade: not ("caixa" or "resma" or "incerta") } or
        { Gramatura: not (null or 75 or 90) } => new(v, "fora do domínio"),
        _ => new(v, "conferir")
    };
}
```

**Reescreva `src/Resma.Web/Leitura/LeitorDeMensagem.cs` por inteiro**

```csharp
using Microsoft.Extensions.AI;
using System.Text.Json;

public class LeitorDeMensagem(IChatClient chat)
{
    public const string Direto = """
        Extraia a solicitação final do cliente sobre papel A4.
        Quantidade é o número de embalagens pedidas, ou null se não informado.
        Unidade deve ser "caixa", "resma" ou "incerta" se omitida.
        Gramatura é o peso do papel em g/m² (75 ou 90), ou null se omitido.
        Responda só com o objeto JSON. Não adivinhe dados.
        """;

    public async Task<Sugestao> Extrair(string texto, CancellationToken ct, string instrucao = Direto)
    {
        if (texto.Length is < 1 or > 4000) return new(null, "tamanho");
        var opcoes = new ChatOptions {
            Temperature = 0, MaxOutputTokens = 120, Seed = 42,
            Reasoning = new() { Effort = ReasoningEffort.None }
        };
        try
        {
            var r = await chat.GetResponseAsync<Leitura>(
                new ChatMessage[] { new(ChatRole.System, instrucao), new(ChatRole.User, texto) },
                options: opcoes, useJsonSchemaResponseFormat: true, cancellationToken: ct);
            if (r.FinishReason != ChatFinishReason.Stop) return new(null, "incompleta");
            return Sugestao.Conferir(r.TryGetResult(out var v) ? v : null);
        }
        catch (JsonException) { return new(null, "ilegível"); }
    }

    public async Task<string> Ler(string texto, CancellationToken ct)
    {
        var sugestao = await Extrair(texto, ct);
        return sugestao is { Estado: "conferir", Valor: { } valor }
            ? "Confira o pedido. " + valor.ParaConferir()
            : "Leitura sem confirmação. Confira a mensagem e preencha os campos.";
    }
}
```

Compare o modelo com um formulário de papel. No lugar de uma folha em branco você envia três quadrinhos com os nomes dos campos. O cliente .NET obtém a descrição a partir do tipo genérico `Leitura` e o adaptador a traduz para o provedor. Ao voltar, `TryGetResult` tenta interpretar o objeto no tipo solicitado. Abra o tipo no editor. Que valores seriam impossíveis de representar se o primeiro e o terceiro campos fossem inteiros obrigatórios?

`ChatRole.System` dá a instrução estável. `User` leva os dados variáveis. Um esquema descreve o formato esperado. Nem separar mensagens nem restringir a geração prova que o conteúdo é verdadeiro. Limitamos a saída em tokens e recusamos o fim anormal mesmo quando o prefixo parece aproveitável. Temperatura baixa e semente facilitam repetir o ensaio sem garantir igualdade entre versões.

**Arquivo `tests/Resma.Tests/Formato.cs`**

```csharp
public class Formato
{
    [Theory]
    [InlineData("{", "ilegível")]
    [InlineData("""{"Quantidade":2,"Unidade":"A4","Gramatura":75}""", "fora do domínio")]
    [InlineData("""{"Quantidade":10,"Unidade":"caixa","Gramatura":null}""", "conferir")]
    [InlineData("""{"Quantidade":1,"Unidade":"caixa","Gramatura":null}""", "conferir")]
    public async Task Cartoes(string json, string estado)
    {
        using var eco = new Eco(json);
        var s = await new LeitorDeMensagem(eco).Extrair("Uma caixa com dez resmas", TestContext.Current.CancellationToken);
        Assert.Equal(estado, s.Estado);
    }
}
```

Execute `./m testar`. Troque temporariamente o terceiro resultado esperado por “fora do domínio”. O teste deve falhar. Dez é válido em outro pedido. Restaure. Repita a frase na mesa com o modelo real e compare o que aparece com a decisão de `Conferir`. Veja por que mantivemos dois métodos. `Extrair` devolve o valor e a causa para o programa medir. `Ler` apresenta os campos aceitos ou uma orientação de recuperação para quem atende. O JSON faz parte da conversa entre programas. A vendedora confere a compra.

**O plural.** Para “resmas x 8”, o modelo respondeu “resmas”. Vale contar como acerto?

**Conferência.** No contrato publicado, falhou. Podemos definir outra comparação com remoção do plural para duas palavras conhecidas. Guarde as duas contagens e a saída original. Na próxima etapa vamos exigir algo que um esquema sozinho não fornece, a ligação entre o número e a compra.

[Sumário](Sum%C3%A1rio.md) · [Mostre o trecho de onde veio o número](08%20-%20Mostre%20o%20trecho%20de%20onde%20veio%20o%20n%C3%BAmero.md)
