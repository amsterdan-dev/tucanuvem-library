# 7. O preço conhecido no balcão

O café está na folha de preços do balcão. O arroz exige uma ligação. Um minuto depois chega outro pedido de arroz. Se a folha vale para todo o turno, quantas ligações precisamos fazer?

Faça duas marcas distintas no papel. Uma marca cada vez que alguém pediu um preço. A outra, cada vez que o fornecedor foi consultado. É possível dar três respostas corretas e ainda pagar por uma ligação desnecessária.

## Separe as duas economias

Em `aulas/07.cs`, dê a `Consultar` um dicionário com preços já confirmados. A chave agora identifica um produto, ao contrário da posição de uma linha no arquivo. Se o produto estiver lá, devolva imediatamente o inteiro. Caso contrário, use a função `buscar` recebida. Injetar essa função nos permite contar chamadas e segurar a primeira resposta pelo tempo que quisermos.

Para representar esses dois finais vamos experimentar `ValueTask<int>`. Esse valor pode transportar o próprio inteiro quando o preço já é conhecido, ou envolver a tarefa que está buscando a informação. Evitamos exigir uma nova tarefa para representar cada resposta local. O dicionário, por sua vez, evita uma nova viagem. São decisões independentes. Trocar o tipo de retorno sozinho não mantém o preço na folha.

```csharp
static partial class Esteira
{
    static ValueTask<int> Consultar(int produto, Dictionary<int, int> tabela,
                                   Func<int, Task<int>> buscar)
    {
        if (tabela.TryGetValue(produto, out int preco)) return new(preco);
        return new(buscar(produto));
    }

    public static async Task Aula07(bool erro, string[] args)
    {
        var tabela = new Dictionary<int, int> { [1] = 790 };
        var resposta = new TaskCompletionSource<int>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        int viagens = 0;
        Task<int> Buscar(int produto)
        {
            viagens++;
            return produto == 2 ? resposta.Task : Task.FromResult(790);
        }
        int cafe = await Consultar(1, tabela, Buscar);
        var arroz = Consultar(2, tabela, Buscar);
        bool aguardou = !arroz.IsCompleted;
        resposta.SetResult(930);
        int valor = await arroz;
        if (!erro) tabela[2] = valor;
        int repetido = await Consultar(2, tabela, Buscar);
        Console.WriteLine($"viagens={viagens} arroz={repetido}");
        if (cafe != 790 || !aguardou || repetido != 930) throw new Exception("preços");
        Exigir(viagens == 1, "consulta repetida");
    }
}
```

## Faça as contas à mão

| Passo | Folha antes de consultar | Viagens acumuladas |
| --- | --- | ---: |
| Café | Café | 0 |
| Primeiro arroz | Café | 1 |
| Segundo arroz, após anotar | Café e arroz | 1 |

```bash
docker compose run --rm -T dev bash montar 07 aula
docker compose run --rm -T dev bash montar 07 erro

./m aula 07
./m erro 07
docker compose run --rm -T dev bash validar 07
```

A versão defeituosa também imprime `arroz=930`. A linha que ela deixa de executar é a anotação da resposta. Na segunda busca, o fornecedor de teste já sabe responder de imediato. Por isso um teste que cronometre a demora poderia ignorar a viagem extra. A contagem mostra `viagens=2` mesmo quando o relógio quase não mexeu.

## Quem pode usar a resposta duas vezes

No exemplo aguardamos cada valor uma única vez. Para guardar o resultado, copiamos o inteiro confirmado. A [análise de ValueTask](https://devblogs.microsoft.com/dotnet/understanding-the-whys-whats-and-whens-of-valuetask/) explica por que esse cuidado importa. Outra implementação pode se apoiar em uma fonte reutilizável. Depois do consumo, o mesmo espaço pode servir a outra operação. Se dois interessados precisam compartilhar a operação, converta uma vez com `AsTask()` antes de consumir e entregue a mesma tarefa aos dois.

Ter um valor maior para copiar também custa. A biblioteca pode até reutilizar tarefas prontas para alguns resultados. Prefira a simplicidade de `Task<T>` quando quase tudo espera, vários clientes compartilham o mesmo pedido ou as medições ainda não apontam custo relevante nas respostas imediatas. Nosso experimento mede viagens. Para justificar a escolha de tipo por desempenho, compare as duas assinaturas com a proporção real de acertos.

## A mesma frase em dois idiomas

Um cliente pede a descrição de um produto em português e outro em espanhol. A tabela usa apenas o código do produto. Quantas viagens deve haver?

**Comentário.** Uma por combinação ainda desconhecida de produto e idioma. Economizar a segunda pode entregar o texto na língua errada. O mesmo vale para o dia de vigência dos preços. E se a primeira consulta nunca terminar? Precisamos deixar o comprador desistir.

---

[A quarta linha ficou para quem](06%20-%20A%20quarta%20linha%20ficou%20para%20quem.md) · [Sumário](Sum%C3%A1rio.md) · [O pedido de parar](08%20-%20O%20pedido%20de%20parar.md)
