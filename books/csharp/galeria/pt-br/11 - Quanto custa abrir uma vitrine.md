# 11. Quanto custa abrir uma vitrine

O guia pede no máximo três obras por vez. Uma pessoa descobre que pode pedir a mesma vitrine quatro vezes na mesma mensagem, dando um nome diferente para cada cópia. Cada seleção individual passa no teste do tamanho. Ainda assim, o conjunto merece ser aceito?

## Calcule em voz alta

Vamos criar uma unidade de custo para este esquema. A lista custa um ponto para abrir. Cada campo simples custa um ponto por item estimado. A lista pode devolver três obras, e o pedido traz dois campos para cada uma. Uma abertura mais três vezes dois dá sete. Quatro seleções independentes custam 28.

Escolhemos um teto de 18 para o exercício. Duas listas desse tamanho passam. Três já ultrapassam o teto. A consulta é rasa em todos os casos. Limitar só o número de níveis não reconhece esse crescimento na largura.

![Uma lista com custo 7 chega ao banco. Quatro listas custam 28 e são recusadas antes da leitura com o orçamento 18.](imagens/limite.png)

## Acrescente a regra em aulas/11.cs

Retome o argumento `regras` em `Executar`. Preserve as regras comuns de validação com `CoreRules` e acrescente o [analisador de complexidade](https://graphql-dotnet.github.io/docs/guides/complexity-analyzer/). Configure o custo dos objetos, dos campos escalares e a estimativa para listas. Aplique também um limite de profundidade. Para a contraprova, relaxe o teto de custo sem mudar o pedido.

```csharp
using GraphQL.Validation;
using GraphQL.Validation.Complexity;
using GraphQL.Validation.Rules.Custom;

static partial class Galeria
{
    const string Larga = """
        { a:obras { titulo autoria } b:obras { titulo autoria }
          c:obras { titulo autoria } d:obras { titulo autoria } }
        """;
    static IEnumerable<IValidationRule> Limites(int teto = 18) =>
        DocumentValidator.CoreRules.Append(new ComplexityValidationRule(new ComplexityOptions {
            MaxDepth = 4, MaxComplexity = teto, DefaultScalarImpact = 1,
            DefaultObjectImpact = 1, DefaultListImpactMultiplier = 3
        }));

    public static async Task Aula11(bool erro, string[] args)
    {
        await MontarMostra();
        var bd = new Leituras();
        using var esquema = Vitrine(bd);
        var regras = Limites(erro ? 300 : 18);
        var a = await Executar(esquema, "{ obras { titulo autoria } }", regras: regras);
        var simples = bd.Total;
        bd.Total = 0;
        var b = await Executar(esquema, Larga, regras: regras);
        Console.WriteLine($"normal={simples} larga={bd.Total}");
        Exigir(a["errors"] == null && simples == 2 && (string?)b["errors"]?[0]?["extensions"]?["code"] == "COMPLEXITY" && bd.Total == 0,
            "barrar custo antes do SQL");
        const string duas = "{ a:obras { titulo autoria } b:obras { titulo autoria } }";
        const string tres = "{ a:obras { titulo autoria } b:obras { titulo autoria } c:obras { titulo autoria } }";
        bd.Total = 0;
        var dentro = await Executar(esquema, duas, regras: regras);
        if (dentro["errors"] != null || bd.Total != 3)
            throw new Exception("duas listas devem passar com uma carga de autorias");
        bd.Total = 0;
        var fora = await Executar(esquema, tres, regras: regras);
        if ((string?)fora["errors"]?[0]?["extensions"]?["code"] != "COMPLEXITY" || bd.Total != 0)
            throw new Exception("três listas devem parar antes do SQL");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 11 aula
docker compose run --rm -T dev bash montar 11 erro

./m aula 11
./m erro 11
docker compose run --rm -T dev bash validar 11
```

A resposta protegida informa código `COMPLEXITY` e o contador para a consulta larga fica em zero. O pedido simples executa dois comandos. Com o limite frouxo observamos cinco comandos para o pedido largo, quatro leituras da lista e uma carga compartilhada das autorias. O custo 28 representa uma estimativa da consulta. A diferença para o número de comandos é esperada.

Teste agora a previsão perto do limite. Com dois apelidos, o custo é 14. Observe duas leituras da lista e uma carga compartilhada de autorias. Com três apelidos, o custo sobe para 21. Espere `COMPLEXITY` e nenhuma ida ao banco. Só testamos essa fronteira após confirmar a recusa das quatro listas. Um multiplicador errado de dois poderia aceitar três e recusar quatro, passando despercebido nos extremos.

## Calibre pelo que dói

Uma consulta que obtém quatro artistas em memória pode ser mais barata que um campo que consulta um serviço remoto. Registre duração, linhas, espera e trabalho por operação em tráfego representativo. Teste os documentos reais dos clientes antes de reduzir o teto. Se mudar a quantidade máxima por página, reveja também o multiplicador.

Pense numa exposição em que o guia só executa dez perguntas conhecidas. Cadastrar previamente as operações aprovadas reduz o espaço de combinações. A entrada de cada uma ainda exige validação e autorização. Veja as [opções de proteção de um servidor GraphQL](https://graphql.org/learn/security/). Nenhuma unidade deste exercício substitui limites de tempo, volume de entrada e taxa por cliente.

---

[O último quadro da página](10%20-%20O%20%C3%BAltimo%20quadro%20da%20p%C3%A1gina.md) · [Sumário](Sum%C3%A1rio.md) · [A troca de nome que quebrou o totem](12%20-%20A%20troca%20de%20nome%20que%20quebrou%20o%20totem.md)
