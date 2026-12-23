# 2A. Tipos numéricos e conversões

Sobram sete exemplares para distribuir igualmente entre dois balcões. A bibliotecária faz duas perguntas. “Quantos entrego a cada balcão agora?” e “Em média, quantos exemplares há por balcão?”. Guarde as duas respostas. Se o computador mostrar o mesmo número nas duas contas, vamos descobrir onde a metade se perdeu.

## Mapa do capítulo

- Entender o que um tipo diz ao compilador sobre valores e operações.
- Comparar os inteiros do C# por tamanho, intervalo e presença de sinal.
- Prever o resultado de uma divisão, de uma conversão e de um estouro.
- Escolher entre `float`, `double` e `decimal` com exemplos do Circula.

## Um saldo tem tipo antes de ter valor

Em `int available = 1;`, `int` é o tipo, `available` é o nome da variável e `1` é um literal inteiro. O tipo determina os valores que cabem ali e as operações que fazem sentido. Uma quantidade pode ser somada a outra. Um título pode ser concatenado com outro texto. O compilador usa os tipos para decidir qual operação a expressão pede.

Em `var available = 1;`, o compilador infere `int` a partir do literal. O tipo continua fixo durante o programa. Já `const int Capacity = 20;` dá nome a um valor conhecido durante a compilação. O saldo atual precisa poder mudar, então ele pertence a uma variável comum. Em `available = available - 1`, primeiro se calcula a expressão da direita com o saldo antigo e depois se guarda o resultado na variável.

## Inteiros com e sem sinal

Um byte contém oito bits. Cada bit pode representar dois estados, então oito bits permitem 256 combinações. Um inteiro **sem sinal** de oito bits usa essas combinações de 0 a 255. Um inteiro **com sinal** usa parte delas para representar negativos. Para N bits, há 2 elevado a (N − 1) valores negativos e a mesma quantidade de valores a partir de zero. Para 8 bits com sinal, isso significa 128 valores de −128 a −1 e 128 de 0 a 127.

| Bits | Com sinal e intervalo | Sem sinal e intervalo |
| --- | --- | --- |
| 8 | `sbyte`, −128 a 127 | `byte`, 0 a 255 |
| 16 | `short`, −32.768 a 32.767 | `ushort`, 0 a 65.535 |
| 32 | `int`, −2.147.483.648 a 2.147.483.647 | `uint`, 0 a 4.294.967.295 |
| 64 | `long`, −9.223.372.036.854.775.808 a 9.223.372.036.854.775.807 | `ulong`, 0 a 18.446.744.073.709.551.615 |

`int` é o nome curto de `System.Int32` e tem **32 bits** tanto em processos de 32 quanto de 64 bits. `long` é `System.Int64` e tem 64 bits. Em Go, o tamanho de `int` depende da implementação. Os tipos adaptados ao tamanho de ponteiro em C# se chamam `nint` e `nuint`. Aparecem, por exemplo, ao conversar com bibliotecas nativas. Para o saldo e os argumentos da nossa CLI, `int` tem folga e combina com APIs como `int.TryParse`. Use `byte` para trabalhar com um byte de um arquivo ou protocolo. A regra de estoque positivo continua sendo uma validação do negócio mesmo se a representação permitir apenas valores sem sinal. [Tipos integrais do C#](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/integral-numeric-types)

## Ampliação, redução e overflow

Abra `docker compose exec dev bash` na máquina se ainda não estiver em `/work`. Antes de rodar, tente prever o resultado de cada linha. Vamos colocar os laboratórios em `laboratorio/` na raiz da solução, fora da árvore de código da CLI. `dotnet run --file` compila um programa pequeno a partir de um único arquivo com o SDK do .NET 10. Os arquivos criados nessa pasta são independentes uns dos outros.

```bash
# dev
mkdir -p laboratorio
```

Há duas prateleiras no exemplo. Para o exercício, altere `shelfNumber`. Anote o que espera ver com `255`, `256` e `260` antes de executar cada versão.

Leia uma linha do programa antes de transcrevê-lo. Se `shelfAsInt` vale 200, `$"Prateleira {shelfAsInt}"` produz o texto `Prateleira 200`. O `$` habilita a **interpolação**. O programa calcula a expressão entre chaves e insere o resultado no texto. Se você retirar apenas o `$`, o que aparecerá no console? As chaves e o nome da variável passam a fazer parte do texto literal.

**Arquivo `laboratorio/02a-inteiros.cs`**

```csharp
short firstShelf = 200;
int shelfAsInt = firstShelf;
long totalAcrossBranches = 3_000_000_000L;

int shelfNumber = 260;
byte wrapped = unchecked((byte)shelfNumber);

byte first = 200;
byte second = 100;
var total = first + second;

Console.WriteLine($"int: {int.MinValue} a {int.MaxValue}");
Console.WriteLine($"nint: {IntPtr.Size * 8} bits");
Console.WriteLine($"Prateleira {shelfAsInt}, rede {totalAcrossBranches}");
Console.WriteLine($"{shelfNumber} em byte sem checagem: {wrapped}");
Console.WriteLine($"{first} + {second}: {total} ({total.GetType().Name})");

try
{
    Console.WriteLine(checked((byte)shelfNumber));
}
catch (OverflowException)
{
    Console.WriteLine($"{shelfNumber} não cabe em byte.");
}

int maximum = int.MaxValue;
Console.WriteLine($"Próximo valor sem checagem: {unchecked(maximum + 1)}");

try
{
    Console.WriteLine(checked(maximum + 1));
}
catch (OverflowException)
{
    Console.WriteLine("O total ultrapassou int.MaxValue.");
}
```

```bash
# dev
dotnet run --file laboratorio/02a-inteiros.cs
```

Para repetir o laboratório na máquina, use `./m dotnet run --file laboratorio/02a-inteiros.cs`. O `--file` escolhe um arquivo C# isolado. Já `./m cli` seleciona o projeto do Circula. Antes de rodar, descubra em qual dos dois programas está o cast que você quer observar.

Todo `short` cabe num `int`, então o compilador aceita a ampliação sem cast. Um `int` pode exceder a faixa de `byte`, então a redução exige `(byte)`. Com `unchecked`, os bits que excedem o destino são descartados. Como 260 equivale a 256 mais 4, sobra `4`. Com `checked`, o mesmo cast lança `OverflowException`. A soma de dois `byte` é feita em `int`, por isso 200 mais 100 dá `300 (Int32)`. Essa promoção acontece antes de guardar o resultado. O `L` no literal de três bilhões explicita que ele é `long`, e os sublinhados separam dígitos para leitura.

No segundo experimento, somar 1 a `int.MaxValue` em `unchecked` dá `int.MinValue`. A versão `checked` lança a exceção antes que o resultado possa ser impresso. Aqui os valores passam por variáveis para observar o comportamento durante a execução. Se declarar `const int maximum = int.MaxValue`, a expressão constante `checked(maximum + 1)` passa a dar erro de compilação. As próximas etapas voltam a tratar exceções com mais calma.

No próximo capítulo, vamos experimentar a conversão de texto com `int.TryParse`. A chamada `int.TryParse("2147483648", out _)` retorna `false`. Aqui a falha acontece ao converter o **texto** para a faixa de `int`. O cast anterior começa com um **valor numérico** e tenta representá-lo em outro tipo. [Conversões numéricas](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/numeric-conversions) · [checked e unchecked](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/statements/checked-and-unchecked)

## Divisão, aproximação e dinheiro

Imagine que a biblioteca recebeu sete exemplares para distribuir em dois balcões. Uma resposta possível é três exemplares em cada balcão e um no depósito. Divisão inteira devolve o quociente truncado em direção a zero. O operador `%` devolve o resto. Se quisermos a média matemática, convertemos um operando **antes** da divisão.

Dentro de uma interpolação, os dois-pontos separam a expressão de uma opção de exibição. Em `{measurement:G17}`, o formato geral usa até 17 algarismos significativos. `G9` pede até nove. Já `0.00` mostra duas casas decimais. Mudar a exibição deixa intacto o valor guardado. O exemplo escolhe a cultura invariável para usar ponto decimal em todas as máquinas.

**Arquivo `laboratorio/02a-medidas.cs`**

```csharp
using System.Globalization;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

int items = 7;
int desks = 2;
Console.WriteLine($"{items / desks} por balcão, sobra {items % desks}");
Console.WriteLine($"Média: {(double)items / desks}");
Console.WriteLine($"Conversão depois da divisão: {(double)(items / desks)}");

float smallMeasurement = 0.1f;
double measurement = 0.1 + 0.2;
decimal totalFee = 0.1m + 0.2m;

Console.WriteLine($"float: {smallMeasurement:G9}");
Console.WriteLine($"double: {measurement:G17}");
Console.WriteLine($"decimal: {totalFee}");
Console.WriteLine($"Multa arredondada: {Math.Round(1.245m, 2, MidpointRounding.ToEven):0.00}");
```

```bash
# dev
dotnet run --file laboratorio/02a-medidas.cs
```

O programa imprime a média `3.5`. Na conversão realizada depois da divisão inteira, a parte fracionária já se perdeu e o resultado exibido é `3`. Veja também o `double` aparecer como `0.30000000000000004`, enquanto a soma dos dois valores `decimal` dá `0.3`.

| Tipo | Precisão aproximada | Uso comum |
| --- | --- | --- |
| `float` | 6 a 9 dígitos significativos | Dados que já usam precisão simples, como certas APIs gráficas |
| `double` | 15 a 17 dígitos significativos | Medidas, médias e cálculos numéricos de uso geral |
| `decimal` | 28 a 29 dígitos significativos | Valores monetários quando a aritmética decimal é importante |

`float` e `double` representam frações em base binária. A fração decimal `0.1` fica entre valores representáveis e precisa ser aproximada. Os sufixos `f` e `m` produzem literais `float` e `decimal`. Um literal com ponto e sem sufixo, como `0.1`, é `double`. `decimal` representa muitas frações decimais exatamente, mas continua tendo precisão finita. Para dinheiro, também combine a regra de arredondamento. No laboratório, `ToEven` leva `1.245` a `1.24` porque, no empate, escolhe o resultado cujo último dígito é par. [Tipos de ponto flutuante e decimal](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/floating-point-numeric-types)

## Exercício

Troque o número da prateleira por 255 e depois 256. Preveja o resultado dos dois casts. Em seguida, mude o número de exemplares para 9 e compare a divisão inteira, o resto e a média. No [capítulo 2B](02b%20-%20Texto%20e%20decisoes.md), vamos receber a quantidade como texto e transformar essas diferenças em respostas do Circula.

**Confira seu raciocínio.** O maior `byte` é 255. O número 256 vira zero numa conversão sem checagem e provoca uma exceção numa conversão verificada. Já nove livros dão quatro por balcão e sobra um. A média é 4,5. Converter para `double` depois de dividir os inteiros apenas representa o 4 que já perdeu a fração.
