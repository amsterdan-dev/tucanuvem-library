# 7. A etiqueta que pode faltar

A gravura Vento está aberta ao público. A equipe deixou uma anotação sobre a moldura. O guia pede título e nota ao mesmo tempo. A visitante deve perder o título porque não pode ler a nota?

## Leia uma promessa de baixo para cima

Compare as declarações `nota: String` e `nota: String!`. Na primeira o contrato admite o valor nulo. Na segunda ele garante um texto se o objeto for entregue. Quando a função da nota falha, o executor precisa construir uma resposta compatível com o contrato.

Se a nota puder ser nula, basta registrar o erro e deixar aquele espaço vazio. Se ela for obrigatória, o servidor não pode devolver uma obra com uma nota nula. A ausência sobe até o primeiro nível que admite nulo. É o que chamamos de **propagação de nulo**.

![A nota recusada pode deixar a obra legível ou anular a obra inteira. Nos dois casos o erro registra o caminho até a nota.](imagens/nulo.png)

## Mude uma declaração em aulas/07.cs

Use a mesma política nas duas versões. Faça a função recusar a leitura pública com uma mensagem curta, sem reproduzir a observação. A única mudança experimental é a obrigatoriedade. No pedido da equipe confira o texto, para provar que a fonte de dados continua disponível.

```csharp
static partial class Galeria
{
    static Schema ComNota(bool equipe, bool obrigatoria)
    {
        var tipo = Etiqueta();
        IGraphType contrato = obrigatoria ? new NonNullGraphType(new StringGraphType()) : new StringGraphType();
        tipo.Field("nota", contrato).Resolve(_ =>
            equipe ? "Rever moldura" : throw new ExecutionError("Nota reservada"));
        return Exposicao(equipe, false, tipo);
    }

    public static async Task Aula07(bool erro, string[] args)
    {
        const string q = "{ obra(id:1){ titulo nota } }";
        using var publico = ComNota(false, erro);
        using var interno = ComNota(true, false);
        var a = await Executar(publico, q);
        var b = await Executar(interno, q);
        var item = a["data"]!["obra"];
        Exigir(item is JsonObject obra && (string)obra["titulo"]! == "Vento" &&
            obra.ContainsKey("nota") && obra["nota"] == null &&
            a["errors"] is JsonArray { Count: 1 } erros &&
            (string?)erros[0]?["message"] == "Nota reservada" &&
            JsonNode.DeepEquals(erros[0]?["path"], new JsonArray("obra", "nota")) &&
            b["errors"] == null &&
            (string)b["data"]!["obra"]!["nota"]! == "Rever moldura", "manter o título sem revelar a nota");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 07 aula
docker compose run --rm -T dev bash montar 07 erro

./m aula 07
./m erro 07
docker compose run --rm -T dev bash validar 07
```

## Leia também o caminho do erro

Na experiência corrigida, o visitante recebe `titulo` com Vento e `nota` com valor nulo. O primeiro registro de `errors` tem `path` igual a `["obra","nota"]`. Na versão obrigatória, a própria `obra` volta nula. Compare com a ficha inexistente do capítulo 5. O mesmo nulo na tela pode expressar ausência normal ou falha de resolução. A [estrutura de resposta](https://graphql.org/learn/response/) ajuda o cliente a diferenciar essas situações.

Exija que a chave `nota` exista com valor nulo. Um objeto que omite a chave não descreve a mesma resposta. Confira ainda que o único erro diga `Nota reservada` e aponte para o caminho inteiro, da obra até a nota. Na ficha da equipe espere a anotação e nenhuma falha.

Se houvesse risco até em revelar que existe uma nota, mude a política de exposição. Aqui o campo existe para todos, e a leitura do conteúdo é restrita. Não use detalhes de banco, nomes pessoais ou caminhos internos para explicar a recusa.

## Faça a previsão para uma lista

Considere `[Obra!]` e `[Obra]`. Nos dois casos a lista admite nulo. No primeiro, uma obra que precise se tornar nula pode invalidar a lista inteira. No segundo, a posição pode ficar vazia e os demais itens sobreviverem. Desenhe os dois resultados.

Em uma agenda, declare uma fotografia de perfil obrigatória só se estiver disposto a perder o compromisso inteiro quando essa fotografia faltar. O sinal pequeno no contrato tem consequências visíveis para quem usa a tela.

---

[Uma obra ainda em segredo](06%20-%20Uma%20obra%20ainda%20em%20segredo.md) · [Sumário](Sum%C3%A1rio.md) · [A fila de consultas no banco](08%20-%20A%20fila%20de%20consultas%20no%20banco.md)
