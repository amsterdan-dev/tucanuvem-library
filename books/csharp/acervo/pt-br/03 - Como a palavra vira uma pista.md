# 3. Como a palavra vira uma pista

A fotografia já aparece na lista. Joana tenta de novo, agora com a grafia que viu na etiqueta de papel, “PRAÇA-Das Artes!”. Quais partes dessa etiqueta entrarão na pesquisa?

## Desenhe um índice à mão

Escreva três linhas em um papel. A primeira contém “praça” e o código da foto 1. A segunda contém “artes” e os códigos das fotos 1 e 2. A terceira contém “ponte” e o código da foto 3.

Se a pergunta exigir as duas primeiras palavras, interseccione as listas. Sobra 1. Se bastar uma das palavras, faça a união. Sobram 1 e 2. Essa direção, da palavra para os documentos, dá nome ao **índice invertido**. Ele pode guardar também posições e frequências para responder perguntas como “essas palavras vieram juntas?”.

O desenho antecipa a regra do capítulo seguinte. A forma `prac` só aparecerá quando configurarmos a transformação da palavra.

![A etiqueta e o pedido passam por uma análise até chegar ao termo prac e ao código F-01. A tela conserva o título original.](imagens/pistas.png)

## Pergunte ao analisador antes de culpar a consulta

Um **token** é uma unidade da sequência que sai da análise. A [API de análise](https://docs.opensearch.org/latest/api-reference/analyze-apis/) deixa observar essa sequência diretamente. Em `aulas/03.cs` escreva uma chamada para o analisador `standard`. Guarde a ordem. Tente prever se o hífen vira uma unidade, se “das” desaparece e se a cedilha se perde.

```csharp
static partial class Acervo
{
    static async Task<string[]> Tokens(string rota, string analisador, string texto)
    {
        var doc = await Enviar("POST", rota + "_analyze", new { analyzer = analisador, text = texto });
        return doc["tokens"]!.AsArray().Select(t => (string)t!["token"]!).ToArray();
    }
    public static async Task Aula03(bool erro, string[] args)
    {
        var termos = await Tokens("", "standard", "PRAÇA-Das Artes!");
        Console.WriteLine(string.Join(" | ", termos));
        if (erro && !termos.SequenceEqual(["praça", "das", "artes"]))
            throw new Exception("controle do analisador padrão");
        Exigir(termos.SequenceEqual([erro ? "praca" : "praça", "das", "artes"]),
            "preservar o acento na análise padrão");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 03 aula
docker compose run --rm -T dev bash montar 03 erro

./m aula 03
./m erro 03
docker compose run --rm -T dev bash validar 03
```

A saída é `praça | das | artes`. A quebra separou as palavras, a caixa mudou e a cedilha sobreviveu. Na falha trocamos apenas a previsão sobre essa cedilha. A resposta do serviço é a mesma. Esse ensaio ajuda a desfazer uma intuição comum de quem vem da comparação em C# do primeiro capítulo.

## Investigue uma frase

Antes do retorno em `Tokens` imprima `Console.WriteLine(doc.ToJsonString())`. Procure `position` e os deslocamentos de início e fim. A posição permite distinguir a ordem das palavras. Os deslocamentos localizam o trecho correspondente no texto de origem. Restaure o arquivo depois da inspeção.

Transfira a experiência para “Rua 7-A”. Se o A distinguir o prédio de uma rua inteira, perder a relação entre essas partes será caro. Uma boa saída é guardar o código de endereço em campo próprio e manter outra representação para descrição livre. No próximo capítulo vamos testar quais diferenças podemos apagar com segurança para as fotos.

---

[A ficha e a sua cópia de consulta](02%20-%20A%20ficha%20e%20a%20sua%20c%C3%B3pia%20de%20consulta.md) · [Sumário](Sum%C3%A1rio.md) · [Onde o acento faz diferença](04%20-%20Onde%20o%20acento%20faz%20diferen%C3%A7a.md)
