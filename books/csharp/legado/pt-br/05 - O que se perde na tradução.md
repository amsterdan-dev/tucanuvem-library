# 5. O que se perde na tradução

A ficha 41 e a 43 impedem uma retirada. Joana sabe explicar a diferença. Uma peça ainda está na lavagem. A outra já foi entregue. Se o novo programa guardar somente a resposta da tela, como o turno vai saber qual delas pode seguir para o balcão amanhã?

## Existe vida antes da resposta

Queremos guardar o estado do trabalho. O contrato da consulta continua respondendo SIM ou NAO. São decisões distintas. Uma depende da outra, mas fazer o caminho inverso exige adivinhar.

A equipe da lavanderia confirma a convenção abaixo. O espaço do fim vem do preenchimento de algumas etiquetas. A instrução de trabalho não explica o espaço no começo. Assim, `[L ]` continua na lavagem e `[E ]` continua entregue. Os colchetes aqui mostram os limites da etiqueta.

| Origem | Informação que temos | Decisão |
| --- | --- | --- |
| L com ou sem espaços no fim | em lavagem | aguardar |
| P com ou sem espaços no fim | pronta | permitir retirada |
| E com ou sem espaços no fim | já entregue | impedir nova retirada |
| outro valor | faltam evidências | separar para análise |

Em `aulas/05.cs`, crie uma função que aceite o texto antigo. Faça a parte de fora do programa conhecer a grafia peculiar dos selos. Do lado de dentro use os três nomes compreensíveis. Reserve `null` para a lacuna de interpretação. Experimente um valor desconhecido que não seja o da nossa amostra.

```csharp
static partial class Legado
{
    static string? Traduzir(string selo) => selo.TrimEnd(' ') switch
    {
        "L" => "lavando",
        "P" => "pronta",
        "E" => "entregue",
        _ => null
    };

    public static async Task Aula05(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Preparar(db);
        Exigir(Traduzir("L ") == "lavando" && Traduzir("E ") == "entregue" &&
            Traduzir("P  ") == "pronta" && Traduzir(" P") is null,
            "distinguir preenchimento e espaço inicial");
        string[] esperados = ["lavando","pronta","entregue","?","pronta"];
        var obtidos = new List<string>();
        foreach (var id in Amostra[..5])
        {
            var selo = (string)(await Valor(db,"select selo from ficha where id=$1",id))!;
            var estado = Traduzir(selo) ?? (erro ? "lavando" : "?");
            Console.WriteLine($"ficha={id} [{selo}] -> {estado}");
            obtidos.Add(estado);
        }
        if (erro && (!obtidos.SequenceEqual(["lavando","pronta","entregue","lavando","pronta"]) || Traduzir("X") is not null))
            throw new Exception("controle do selo sem tradução");
        Exigir(obtidos.SequenceEqual(esperados) && Traduzir("X") is null, "separar selo desconhecido de lavagem");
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

No defeito a 44 aparece como `lavando`. Qual seria a resposta pública? A mesma negativa de antes. Os testes de caracterização da rota poderiam continuar verdes, mas um relatório começaria a contar uma peça a mais na máquina. O novo teste guarda uma propriedade que o contrato antigo não consegue expressar.

A tradução delimita uma [camada anticorrupção](https://learn.microsoft.com/en-us/azure/architecture/patterns/anti-corruption-layer). O nome descreve a proteção do significado interno quando falamos com um sistema que usa outra linguagem. Uma função é suficiente para a parte observada. Uma camada maior poderia envolver conversão de unidades, identificadores e erros. Cada valor que decidirmos aceitar precisa de uma justificativa fora do código.

## Dê um destino à dúvida

Preserve o selo bruto para conferência. Faça uma lista com o número da ficha, a fonte que a equipe consultará e quem decide. Nenhum processo automático vai liberar a 44 por causa da migração.

Pense num estoque. Um registro com quantidade desconhecida e outro com zero talvez desabilitem o mesmo botão de compra. Um pede contagem física e o outro pode pedir reposição. Um valor padrão apressado consegue fabricar uma ordem de compra sem que a tela denuncie o erro. É essa perda de informação que o teste impede.

---

[Uma saída para duas implementações](04%20-%20Uma%20sa%C3%ADda%20para%20duas%20implementa%C3%A7%C3%B5es.md) · [Sumário](Sum%C3%A1rio.md) · [Uma coluna que ainda pode faltar](06%20-%20Uma%20coluna%20que%20ainda%20pode%20faltar.md)
