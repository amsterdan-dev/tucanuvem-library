# 4. Onde o acento faz diferença

“Se eu escrever praças, aparece a do meu pai?” A atendente conhece a ficha, mas hesita. Já vimos o que o motor faz com a maiúscula e a cedilha. Ainda não sabemos como lida com o plural.

## Combine critérios antes dos componentes

Na consulta ampla de fotografias, queremos aproximar “Praças”, “praca” e “praça”. Queremos também que “mercado” continue diferente. Esse quarto termo é o controle que impede comemorar um analisador que transforme qualquer palavra na mesma coisa.

Há duas oportunidades de trabalhar. Na gravação, decidimos quais pistas guardar. Na busca por texto, decidimos quais pistas pedir. Se gravarmos apenas `praça` e pedirmos `prac`, as duas metades continuarão desencontradas.

## Monte a sequência em aulas/04.cs

Use o separador de palavras do analisador padrão. Depois aplique três filtros, na ordem em que quer observá-los. `lowercase` cuida da caixa. [`asciifolding`](https://docs.opensearch.org/latest/analyzers/token-filters/asciifolding/) aproxima caracteres de equivalentes ASCII quando disponíveis. O redutor `light_portuguese` aplica regras de redução do português. Essa operação costuma receber o nome de *stemming*. A chave resultante pode ser uma sequência que ninguém diria em voz alta.

Defina o analisador `bairro` nas configurações. Em `mappings` indique quais campos o usarão. Deixe os tipos explícitos e recuse campos imprevistos com `strict`. Vamos examinar cada escolha na próxima ficha. Para este teste interessa chamar `_analyze` no índice que conhece a receita.

```csharp
static partial class Acervo
{
    static object Modelo(bool novo = true) => new {
        settings = new {
            number_of_shards = 1, number_of_replicas = 0, refresh_interval = "-1",
            analysis = new {
                filter = new { raiz = new { type = "stemmer", language = "light_portuguese" } },
                analyzer = new { bairro = new { type = "custom", tokenizer = "standard",
                    filter = novo ? new[] { "lowercase", "asciifolding", "raiz" }
                                  : new[] { "lowercase" } } }
            }
        },
        mappings = new { dynamic = "strict", properties = new {
            codigo = new { type = "keyword" }, publico = new { type = "boolean" },
            tipo = new { type = "keyword" }, titulo = new { type = "text", analyzer = "bairro" },
            descricao = new { type = "text", analyzer = "bairro" }
        } }
    };

    public static async Task Aula04(bool erro, string[] args)
    {
        await Novo("palavras", Modelo(!erro));
        var termos = await Tokens("palavras/", "bairro", "Praças praca praça mercado");
        Console.WriteLine(string.Join(" | ", termos));
        if (erro && !termos.SequenceEqual(["praças", "praca", "praça", "mercado"]))
            throw new Exception("controle de minúsculas");
        Exigir(termos.Length == 4 && termos.Take(3).Distinct().Count() == 1
            && termos[3] != termos[0], "unir as três grafias");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 04 aula
docker compose run --rm -T dev bash montar 04 erro

./m aula 04
./m erro 04
docker compose run --rm -T dev bash validar 04
```

## Leia a sequência como um diagnóstico

Com o controle simplificado aparecem `praças | praca | praça | mercado`. Na composição completa vemos `prac | prac | prac | mercad`. Três grafias se encontram e uma fica separada.

Faça uma experiência em duas rodadas. Na lista da opção `novo`, retire só `, "raiz"`. Rode `./m aula 04` e confira `pracas | praca | praca | mercado` antes da falha `unir as três grafias`. As marcas desaparecem, mas a diferença do plural ainda existe. Reintroduza o último filtro e repita o comando. Assim isolamos sua contribuição. Trocar cinco configurações e observar apenas a primeira foto tornaria a explicação bem mais difícil.

## Uma palavra que merece respeito

Imagine duas escolas, Sábia e Sabiá. Preserve o teste com quatro palavras. Logo depois de `await Novo("palavras", Modelo(!erro));`, acrescente `Console.WriteLine(string.Join(" | ", await Tokens("palavras/", "bairro", "Sábia Sabiá")));`. Rode `./m aula 04`. Na bancada apareceu `sabi | sabi` antes da sequência original. Retire a impressão adicional. É aceitável oferecer ambas em uma sugestão? E preencher automaticamente a matrícula? A mesma comparação pode ser útil para a primeira tarefa e arriscada para a segunda.

Consulte a [montagem de analisadores personalizados](https://docs.opensearch.org/latest/analyzers/custom-analyzer/) para testar uma variação. Mantenha a lista de contraexemplos. Quando mudarmos o tratamento do texto que já foi gravado, precisaremos reconstruir as pistas antigas. Esse será o principal risco do dia da troca.

---

[Como a palavra vira uma pista](03%20-%20Como%20a%20palavra%20vira%20uma%20pista.md) · [Sumário](Sum%C3%A1rio.md) · [Campos com trabalhos diferentes](05%20-%20Campos%20com%20trabalhos%20diferentes.md)
