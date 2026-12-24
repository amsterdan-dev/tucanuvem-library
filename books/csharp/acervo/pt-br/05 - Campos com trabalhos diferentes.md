# 5. Campos com trabalhos diferentes

No verso da foto está escrito F-01. Joana conhece agora duas maneiras de pedir a mesma imagem. Pode dizer “a foto da praça” ou entregar o papel com aquele código. A atendente pode sugerir três praças no primeiro caso. No segundo, três respostas seriam sinal de problema.

## Transforme o balcão em quatro fichas

As fichas F-01 e F-02 são fotos. Uma tem “Praça das Artes” no título e outra guarda a expressão na descrição. M-03 é o mapa da ponte. C-04 é uma carta particular que menciona a praça. Você vai usá-la como controle interno. Por enquanto trabalhamos com a visão de quem cuida do arquivo, com todos os registros.

Veja as propriedades em `Modelo`. O [tipo text](https://docs.opensearch.org/latest/mappings/supported-field-types/text/) permite que as partes do título e da descrição entrem separadamente no índice. Já `keyword` conserva cada valor do código como uma unidade. Na comparação exata, caixa e hífen importam. O tipo do material também precisa ser contado inteiro. Para `publico` há apenas dois estados possíveis aqui.

## Escreva aulas/05.cs

Crie uma ficha imutável e a rotina de carga. Cada documento recebe o código como `_id` na rota e como campo `codigo` no conteúdo. Por que repetir? A rota permite substituir aquela ficha, enquanto o campo atende consultas exatas e mais tarde servirá à ordenação. Eles só coincidem porque nosso código assim os constrói. Use no laboratório códigos simples que podem ir diretamente na URL.

```csharp
static partial class Acervo
{
    record Ficha(string codigo, string titulo, string descricao,
        string tipo = "foto", bool publico = true);
    static readonly Ficha[] bairro = [
        new("F-01", "Praça das Artes", "Dia de feira"),
        new("F-02", "Mercado", "Praça das Artes"),
        new("M-03", "Ponte", "Mercado", "mapa"),
        new("C-04", "Praça", "Carta pessoal", "carta", false)
    ];
    static async Task Semear(string nome, bool atual = true)
    {
        await Novo(nome, Modelo(atual));
        foreach (var f in bairro)
            await Enviar("PUT", $"{nome}/_doc/{f.codigo}", f);
        await Enviar("POST", nome + "/_refresh");
    }
    static bool MesmoConteudo(JsonNode? fonte, Ficha esperada) =>
        JsonNode.DeepEquals(fonte, JsonSerializer.SerializeToNode(esperada));

    static string Id(JsonNode? hit) => (string)hit!["_id"]!;

    public static async Task Aula05(bool erro, string[] args)
    {
        await Semear("campos");
        var chave = erro ? "f-01" : "F-01";
        var lista = await Buscar("campos", new { query = new { term = new { codigo = chave } } });
        Console.WriteLine($"código={chave} total={lista.Count}");
        if (erro && lista.Count != 0) throw new Exception("controle do código em minúscula");
        Exigir(lista.Count == 1 && Id(lista[0]) == "F-01", "recuperar exatamente F-01");
    }
}
```

Anote os cinco campos de F-01. Ao criar a foto em C#, podemos omitir os últimos dois argumentos. O construtor preenche `tipo` com “foto” e `publico` com `true`. No índice precisamos gravar os cinco. Em `MesmoConteudo` comparamos a árvore JSON recebida com a da ficha completa. Construir outra `Ficha` a partir da resposta antes de comparar poderia disfarçar a ausência de um campo com o valor padrão.

Antes de executar, troque no papel F-01 por f-01. A consulta `term` procura o valor do campo sem aplicar a receita `bairro` da busca textual. Quantas fichas virão?

```bash
docker compose run --rm -T dev bash montar 05 aula
docker compose run --rm -T dev bash montar 05 erro

./m aula 05
./m erro 05
docker compose run --rm -T dev bash validar 05
```

Na execução boa, `total=1` e o identificador é F-01. Na outra, `total=0`. Retire o hífen de F-01 e M-01 no papel. F01 e M01 continuam distintos. Agora guarde só o trecho numérico. As duas coleções passam a disputar o código 01.

## Proponha uma regra ao arquivo

Se a atendente disser que letras maiúsculas e minúsculas são equivalentes no código, normalize tanto a entrada quanto a geração das chaves e procure colisões antes de implantar a mudança. Se houver uma foto cadastrada de cada jeito, será preciso resolver a ambiguidade.

Transfira o raciocínio a um estoque. Uma descrição pode aceitar sinônimos. Um número de série com zeros à esquerda exige outro contrato. Escreva como distinguir os dois no [mapeamento](https://docs.opensearch.org/latest/mappings/) antes de importar o primeiro arquivo.

---

[Onde o acento faz diferença](04%20-%20Onde%20o%20acento%20faz%20diferen%C3%A7a.md) · [Sumário](Sum%C3%A1rio.md) · [Resultados na ordem de quem procura](06%20-%20Resultados%20na%20ordem%20de%20quem%20procura.md)
