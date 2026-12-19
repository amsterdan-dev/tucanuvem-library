# 3. Métodos, repetição e rastreamento

## Mapa do capítulo

- Separar a leitura de argumentos, a regra de estoque e a escrita do resultado.
- Escolher entre `for`, `foreach` e `while` observando quem controla o próximo passo.
- Acompanhar o escopo e a passagem de dados por valor, `ref` e `out`.

## De uma tentativa para várias

Em uma execução, vamos simular leitores chegando em sequência. Cada argumento representa uma tentativa. Uma quantidade inválida encerra a execução com código `2`. Uma quantidade válida que não cabe no saldo apenas recusa aquela tentativa. Assim, a próxima pessoa ainda pode usar o saldo que sobrou. Mudamos o contrato do capítulo 2B. Agora `0` diz que a fila chegou ao fim, mesmo que um dos pedidos tenha sido recusado. Antes de executar `1 2 1` e `1 abc 1`, anote em qual fila o terceiro pedido terá sua vez.

**Arquivo `src/Circula.Cli/Program.cs`**

```csharp
using System.Globalization;

int available = 2;
string[] requests = args.Length == 0 ? ["1", "2"] : args;

foreach (string text in requests)
{
    if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int quantity)
        || quantity <= 0)
    {
        Console.Error.WriteLine($"Quantidade inválida: {text}");
        return 2;
    }

    if (!CanLend(available, quantity))
    {
        Console.WriteLine($"Recusado: solicitado {quantity}, disponível {available}.");
        continue;
    }

    available = RemainingAfterLend(available, quantity);
    Console.WriteLine($"Reservado: {quantity}. Restam {available}.");
}

return 0;

static bool CanLend(int available, int quantity)
{
    return quantity > 0 && available >= quantity;
}

static int RemainingAfterLend(int available, int quantity)
{
    return available - quantity;
}
```

`CanLend` é uma função local do ponto de entrada gerado pelo compilador. A assinatura escrita declara um retorno `bool` e dois parâmetros `int`. Ao chamar `CanLend(available, quantity)`, fornecemos **argumentos**, e a chamada inicializa os **parâmetros** declarados. O `static` impede a função local de capturar o estado ao redor. O saldo entra como dado explícito, o que ajuda quem lê a entender de onde a decisão veio.

O bloco de cada método tem seu escopo. Uma variável declarada dentro do `foreach` pertence ao bloco do loop. `available` foi declarada antes dele e carrega o saldo entre as iterações. A chamada de `RemainingAfterLend` calcula um novo valor. Só quando o chamador o atribui à variável externa o saldo muda.

```bash
# dev
dotnet run --project src/Circula.Cli -- 1 2 1
dotnet run --project src/Circula.Cli -- 1 abc 1
```

Na máquina, `./m cli 1 2 1` entrega três argumentos ao mesmo processo. O que muda se você rodar `./m cli 1` três vezes? Observe quando o programa cria o saldo inicial.

| Tentativa com `1 2 1` | Saldo antes | Decisão | Saldo depois |
| --- | --- | --- | --- |
| 1 | 2 | Reserva 1 | 1 |
| 2 | 1 | Recusa 2 | 1 |
| 3 | 1 | Reserva 1 | 0 |

`continue` termina a iteração atual e vai à próxima. `break` terminaria o loop inteiro e seguiria depois dele. `return` retorna da função atual. Em `1 abc 1`, o `return 2` sai do ponto de entrada ainda na segunda tentativa.

## Como o laço avança

**Arquivo `laboratorio/03-lacos.cs`**

```csharp
string[] queue = ["LEITOR-42", "LEITOR-99"];

foreach (string reader in queue)
{
    Console.WriteLine($"Na fila: {reader}");
}

for (int i = 0; i < queue.Length; i++)
{
    Console.WriteLine($"Posição {i + 1}: {queue[i]}");
}

int available = 2;
while (available > 0)
{
    available--;
    Console.WriteLine($"Restam {available}");
}
```

```bash
# dev
dotnet run --file laboratorio/03-lacos.cs
```

`foreach` pede o próximo item à coleção. O `for` inicializa um índice uma vez, testa a condição antes de cada iteração e atualiza o índice ao fim dela. Aqui ele é útil porque queremos a posição. A comparação usa `i < queue.Length`, pois o maior índice válido é um a menos que o comprimento. `while` é natural quando a continuidade depende do estado, como ainda haver exemplares. Se esquecer de mudar o estado testado, o laço pode rodar indefinidamente.

## Valor, ref e out

Em uma chamada comum, a variável do chamador e o parâmetro são posições diferentes. Para um `int`, o método recebe uma cópia do número. Com `ref`, o método pode ler e alterar a própria variável do chamador. Com `out`, o método precisa atribuir um valor antes do retorno normal. `TryParse` devolve um booleano e escreve um inteiro em `out`. Consulte o booleano antes de usar o número. Tanto `"0"` quanto `"abc"` deixam zero em `quantity`, mas só o primeiro texto foi convertido com sucesso.

**Arquivo `laboratorio/03-parametros.cs`**

```csharp
int balance = 2;

DecrementCopy(balance);
Console.WriteLine($"Após cópia: {balance}");

DecrementReference(ref balance);
Console.WriteLine($"Após ref: {balance}");

bool parsed = int.TryParse("12", out int read);
Console.WriteLine($"Após out: {parsed}, {read}");

static void DecrementCopy(int number)
{
    number--;
}

static void DecrementReference(ref int number)
{
    number--;
}
```

```bash
# dev
dotnet run --file laboratorio/03-parametros.cs
```

A saída mostra o saldo `2` após a primeira chamada e `1` após a segunda. `ref` aparece tanto na assinatura quanto na chamada, indicando que aquela variável pode mudar. O Circula usa o retorno e a atribuição explícita para o saldo. Dessa forma o local da mudança é visível, e `CanLend` permanece uma função pura que produz a mesma decisão para os mesmos argumentos. No próximo capítulo vamos ver o que é copiado quando o argumento tem um tipo de referência. [Parâmetros e modificadores em C#](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/method-parameters)

## Exercício

Troque temporariamente `available = RemainingAfterLend(available, quantity);` por uma chamada que descarta o resultado. Rode `1 2 1` e explique por que a segunda tentativa passa. Recoloque a atribuição antes de seguir para [Exemplares e empréstimos](04%20-%20Exemplares%20e%20emprestimos.md).

**Confira seu raciocínio.** O primeiro pedido calcula 1. Sem a atribuição, o balcão continua contando 2, aceita o pedido de dois e volta a ignorar o saldo calculado. No programa correto sobrou um exemplar, por isso o pedido de dois falha e o último pedido de um cabe. A linha impressa logo após a primeira retirada é a primeira pista.
