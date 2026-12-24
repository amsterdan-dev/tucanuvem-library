# 5. Variáveis, apelidos e erros

Quando uma visitante toca na segunda gravura, o guia pede a obra 2. Alguém testa o número 99. Outra pessoa, por engano, digita a letra x. Os dois últimos pedidos deveriam produzir a mesma tela?

## Escreva o pedido em duas partes

A pergunta é estável. O número muda. Dê à operação o nome `Ver` e declare a variável `$n` do tipo inteiro obrigatório. A notação `ficha:obra` escolhe o nome que o cliente deseja receber na resposta. Esse apelido, ou *alias*, não cadastra outro campo no servidor.

```graphql
query Ver($n: Int!) {
  ficha: obra(id: $n) {
    titulo
  }
}
```

Acompanhe um envio com `{"n":2}`. As variáveis viajam em objeto separado. O cliente evita montar uma pergunta diferente por concatenação de texto. O executor pode conferir se o valor cabe no tipo declarado antes de chamar a função de consulta.

## Distinga entrada inválida e ausência em aulas/05.cs

Declare `id` como argumento de `obra`. O tipo de retorno é anulável. Contabilize cada vez que chegamos à procura da ficha. A experiência usa diretamente o executor para poder isolar o contrato da rota HTTP.

```csharp
static partial class Galeria
{
    static Inputs Variaveis(string json) => new GraphQLSerializer().Deserialize<Inputs>(json)!;
    public static async Task Aula05(bool erro, string[] args)
    {
        var chamadas = 0;
        var raiz = new ObjectGraphType { Name = "Consulta" };
        raiz.Field("obra", Etiqueta()).Argument<NonNullGraphType<IntGraphType>>("id")
            .Resolve(c => {
                chamadas++;
                int id = c.GetArgument<int>("id");
                return obras.SingleOrDefault(o => o.Id == id && o.Publica);
            });
        using var esquema = new Schema { Query = raiz };
        const string q = "query Ver($n:Int!){ ficha:obra(id:$n){ titulo } }";
        var a = await Executar(esquema, q, Variaveis("""{"n":2}"""));
        var b = await Executar(esquema, q, Variaveis("""{"n":99}"""));
        var c = await Executar(esquema, q, Variaveis(erro ? """{"n":0}""" : """{"n":"x"}"""));
        Exigir((string)a["data"]!["ficha"]!["titulo"]! == "Pátio" &&
            b["errors"] == null && b["data"] is JsonObject dados &&
            dados.ContainsKey("ficha") && dados["ficha"] == null &&
            c["errors"] != null && chamadas == 2, "recusar variável de tipo incompatível");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 05 aula
docker compose run --rm -T dev bash montar 05 erro

./m aula 05
./m erro 05
docker compose run --rm -T dev bash validar 05
```

## Leia três respostas em sequência

Para 2, observe `data.ficha.titulo` com “Pátio”. Para 99, `ficha` vale nulo, sem erro. O argumento passou pelas verificações e nenhuma ficha pública correspondeu. Para x, o executor devolve um erro e o contador continua em dois. A troca por 0 no ensaio defeituoso explica por que não basta olhar para a ausência de título. Zero é um inteiro perfeitamente representável. O resolver recebe uma terceira chamada.

O teste primeiro confirma a existência da chave `ficha` e só depois lê o nulo. Em `{"data":{}}` a chave sumiu. Em `{"data":{"ficha":null}}` o cliente recebeu a resposta à pergunta que fez. Apenas verificar se a leitura da chave produz nulo confundiria as duas situações.

Em uma caixa de pesquisa, qual dessas saídas deveria sugerir que a pessoa corrigisse o formato? A última. Para um número conhecido pelo sistema, mas ausente na coleção, ofereça a volta à lista. A mensagem de erro técnico não precisa ir inteira para a tela.

## Duas etiquetas na mesma viagem

Em `Aula05` acrescente `await Executar(esquema, "{ a:obra(id:1){titulo} b:obra(id:2){titulo} }");` depois de `Exigir`. Antes dessa verificação as duas chamadas adicionais mudariam o contador. Desenhe o JSON e rode `./m aula 05`. Confira Vento em `data.a.titulo` e Pátio em `data.b.titulo`. Tire os apelidos mantendo os números diferentes. Repita o comando e leia o conflito de seleção. A mesma chave de resposta teria de representar duas obras. Por fim, retire a linha extra e repita a aula.

Leia sobre [argumentos, aliases e variáveis](https://graphql.org/learn/queries/) e guarde uma observação para o capítulo 11. A possibilidade de repetir um campo com outro nome facilita montar uma tela. Também permite multiplicar trabalho em uma única viagem.

---

[Um pedido pela rede](04%20-%20Um%20pedido%20pela%20rede.md) · [Sumário](Sum%C3%A1rio.md) · [Uma obra ainda em segredo](06%20-%20Uma%20obra%20ainda%20em%20segredo.md)
