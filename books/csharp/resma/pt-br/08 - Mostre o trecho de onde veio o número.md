# 8. Mostre o trecho de onde veio o número

Sublinhe os dois algarismos 2 em “Não quero 2 caixas. Quero 2 resmas de A4 75g.” Se o servidor aceitar como evidência qualquer ocorrência de 2, uma negativa vira autorização. Quanto da frase você devolveria ao revisor?

## O endereço de uma afirmação

Registre mensagem, campo, trecho e posição. Para um trecho inexistente ou repetido, use posição nula. A posição é contada na mesma cadeia UTF-16 usada em C#. Não normalize acentos antes de procurar. Remover caracteres mudaria os deslocamentos.

**Arquivo `src/Resma.Web/Leitura/Apoio.cs`**

```csharp
public record Apoio(int? Mensagem, string Campo, string Trecho, int? Inicio, string Papel)
{
    public static Apoio Localizar(int id, string campo, string original, string trecho)
    {
        var i = original.IndexOf(trecho, StringComparison.Ordinal);
        if (trecho.Length == 0 || i < 0 || i != original.LastIndexOf(trecho, StringComparison.Ordinal))
            return new(id, campo, trecho, null, "sem ocorrência única");
        var antes = original[..i].TrimEnd().ToLowerInvariant();
        var papel = antes.EndsWith("com") ? "possível conteúdo" :
            antes.EndsWith("foram") || antes.EndsWith("não quero") ?
            "referência ou recusa" : "revisar no contexto";
        return new(id, campo, trecho, i, papel);
    }
}
```

`Mensagem` também aceita `null`. Por enquanto conhecemos a mensagem antes da busca. Quando chegarmos a uma conversa inteira, uma citação repetida poderá pertencer a mais de uma fala.

O teste pelo fim do prefixo é pequeno de propósito. “Caixa contendo” já o derrota. Por isso nenhum caminho desse método promove algo a confirmado. Vamos montar trechos candidatos da própria mensagem e deixar o leitor humano comparar com a proposta.

**Em `src/Resma.Web/Pages/Mesa.cshtml`, substitua**

```cshtml
    <p>Com dicionário · @PorRegras.ComDicionario(texto).ParaConferir()</p>
```

**Por**

```cshtml
    <p>Com dicionário · @PorRegras.ComDicionario(texto).ParaConferir()</p>
    @foreach (System.Text.RegularExpressions.Match m in
        System.Text.RegularExpressions.Regex.Matches(texto,
            @"(?i)\b(?:\w+ (?:caixas?|resmas?)|(?:75|90)\s*g)\b"))
    {
        var campo = m.Value.EndsWith("g", StringComparison.OrdinalIgnoreCase)
            ? "gramatura" : "quantidade e unidade";
        var a = Apoio.Localizar(1, campo, texto, m.Value);
        <p>@a.Campo · <mark>@a.Trecho</mark> · @a.Papel</p>
    }
```

**Arquivo `tests/Resma.Tests/Trechos.cs`**

```csharp
public class Trechos
{
    [Fact]
    public void DezExiste()
    {
        const string t = "Uma caixa com dez resmas";
        var a = Apoio.Localizar(1, "quantidade", t, "dez resmas");
        Assert.Equal(14, a.Inicio);
        Assert.Equal("possível conteúdo", a.Papel);
        Assert.Null(Apoio.Localizar(1, "unidade", t, "dez caixas").Inicio);
        Assert.Null(Apoio.Localizar(2, "quantidade", "2 caixas ou 2 resmas", "2").Inicio);
    }
}
```

Rode `./m testar`. Depois abra a mesa e experimente a caixa com dez resmas. O texto de apoio contém dez. Substitua “com” por “contendo”. O rótulo muda, mas o que a escola quer comprar continua igual. Recuse a sugestão digitando 1 e caixa. Deixe a gramatura em branco. Calcular deve pedir confirmação.

**Agora sem marcação.** Qual trecho do pedido inicial permite escolher resma? Experimente fornecer “2” sozinho a `Localizar`, depois “2 resmas”.

**Conferência.** O primeiro é ambíguo. O segundo aparece uma vez, na oração afirmativa. A palavra “Quero” ajuda a explicar sua decisão. Se o cliente só tivesse escrito “2 de A4”, precisaríamos de outra mensagem.

[Sumário](Sum%C3%A1rio.md) · [A pergunta que completa a mensagem](09%20-%20A%20pergunta%20que%20completa%20a%20mensagem.md)
