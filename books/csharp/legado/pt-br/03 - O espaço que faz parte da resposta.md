# 3. O espaço que faz parte da resposta

Experimente adivinhar antes de executar. A ficha 42 contém `[P ]` e a 44 contém `[ P]`. As duas estão prontas?

```bash
docker compose run --rm -T dev bash montar 01 aula 44
./m aula 01 44
```

Os comandos são equivalentes. Escolha um deles e procure as duas linhas de resposta. Na primeira você vê a ficha 42. Na segunda, a 44. Um SIM e um NAO. Joana ainda não confirmou o significado do espaço à esquerda. Se eliminarmos os dois espaços por conveniência, o cliente poderá sair com uma peça cuja situação ninguém confirmou.

## Uma fotografia com propósito

Chamamos de **teste de caracterização** o teste que registra o que o sistema faz hoje. Ele é especialmente útil quando o comportamento foi aprendido por pessoas e nunca virou especificação. O trabalho de [Michael Feathers sobre código legado](https://www.informit.com/store/working-effectively-with-legacy-code-9780131177055) orienta a ideia de encontrar um lugar seguro para experimentar uma mudança.

Escolha uma amostra com diferenças que você teme perder. Para a lavanderia há dois exemplos positivos, uma peça ainda em trabalho, uma que já saiu, a etiqueta duvidosa e um número fora do cadastro. No caderno, escreva os números 41, 42, 43, 44, 45 e 99. Use `./m aula 01 44` trocando o último número pelo da vez. Cada chamada mostra a 42 e depois a ficha pedida. Anote o código e o corpo dessa segunda resposta. Se já observou a 42, a 44 e a 99, aproveite suas anotações. Só depois compare com a tabela.

### Conferência das seis consultas

| Ficha | Selo entre colchetes | Código e corpo |
| --- | --- | --- |
| 41 | [L] | 200 NAO |
| 42 | [P ] | 200 SIM |
| 43 | [E] | 200 NAO |
| 44 | [ P] | 200 NAO |
| 45 | [P] | 200 SIM |
| 99 | ausente | 404 sem corpo |

Transcreva a amostra para `aulas/03.cs`. Escreva os seis valores esperados à mão. Se o teste calcular a expectativa chamando o mesmo interpretador da produção, uma mudança defeituosa pode alterar os dois lados da comparação.

```csharp
static partial class Legado
{
    static readonly int[] Amostra = [41,42,43,44,45,99];
    static readonly Resposta Sim = new(200,"SIM"), Nao = new(200,"NAO"), Ausente = new(404,"");

    static async Task<int> Diferencas(HttpClient tela, Resposta[] referencia, (int Id, Resposta Valor)? unica = null)
    {
        Exigir(referencia.Length == Amostra.Length, "cobrir todas as fichas");
        int total = 0;
        for (int i = 0; i < Amostra.Length; i++)
        {
            var real = await Ler(tela,Amostra[i]);
            if (real == referencia[i]) continue;
            Console.WriteLine($"{Amostra[i]} esperava {referencia[i]} recebeu {real}");
            if (unica is { } prevista && (Amostra[i], real) != prevista)
                throw new Exception("divergência diferente da prevista");
            total++;
        }
        if (unica != null && total != 1) throw new Exception("faltou a divergência prevista");
        return total;
    }

    public static async Task Aula03(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Preparar(db);
        await using var app = Servidor();
        Herdado(app);
        using var tela = await Cliente(app);
        if (erro) await Alterar(db,"update ficha set selo=trim(selo)");
        int n = await Diferencas(tela,[Nao,Sim,Nao,Nao,Sim,Ausente], erro ? (44, Sim) : null);
        Console.WriteLine($"divergências={n}");
        Exigir(n == 0, "respeitar os dois lados do espaço");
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

O ensaio de erro executa uma limpeza em massa. Apenas a 44 diverge. Olhe a linha denunciada e confira se o corpo ou o código mudou. O teste não nos diz se a nova regra é desejável. Ele aponta quem precisa decidir. Por enquanto, registre que a liberação automática dessa ficha é proibida.

## Defina o alcance da fotografia

Escolhemos comparar o texto e o código HTTP. Ainda poderíamos quebrar um leitor sensível a cabeçalhos ou tempo de resposta. Para uma cotação de frete, guarde também moeda, precisão e prazo, fixando o relógio quando necessário. Não grave pedidos pessoais em arquivos de teste. Crie exemplos artificiais com as mesmas condições de contorno. Um caso conhecido de divergência, como o espaço da 44, ajuda a demonstrar que a comparação realmente acusa mudança.

---

[Quem mexe no pedido além da tela](02%20-%20Quem%20mexe%20no%20pedido%20al%C3%A9m%20da%20tela.md) · [Sumário](Sum%C3%A1rio.md) · [Uma saída para duas implementações](04%20-%20Uma%20sa%C3%ADda%20para%20duas%20implementa%C3%A7%C3%B5es.md)
