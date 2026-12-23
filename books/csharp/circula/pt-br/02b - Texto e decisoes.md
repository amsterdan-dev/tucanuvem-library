# 2B. Texto, booleanos e decisões

## Mapa do capítulo

- Distinguir uma string, uma unidade UTF-16 e os bytes enviados a um arquivo.
- Ler argumentos, converter texto e verificar condições com curto-circuito.
- Dar respostas e códigos de saída diferentes para entrada inválida e estoque insuficiente.

## O texto que chega ao Circula

O programa recebe argumentos como `string[]`. O índice começa em zero. Se o array estiver vazio, acessar `args[0]` causa uma exceção. Por isso a CLI precisa examinar `args.Length` antes de acessar essa posição. Um ISBN ou um código de leitor continua como texto mesmo se contiver só números. Converter `"007"` para inteiro produziria `7` e perderia os zeros que fazem parte daquele identificador.

Uma `string` em .NET é uma sequência imutável de unidades UTF-16. Métodos como `Trim()` devolvem o texto resultante, e a variável que apontava para o original só muda se receber outra atribuição. Um `char` guarda uma unidade UTF-16 de 16 bits. Alguns pontos de código, incluindo o emoji abaixo, ocupam duas unidades. Uma letra com marca combinante também pode ocupar várias unidades. Quando o texto vai para um arquivo ou pela rede, a codificação determina como ele vira bytes. Em UTF-8, um ponto de código pode precisar de um a quatro bytes.

**Arquivo `laboratorio/02b-texto.cs`**

```csharp
using System.Globalization;
using System.Text;

string original = "  Café 📚  ";
string title = original.Trim();
char firstUnit = title[0];

Console.WriteLine($"Original: [{original}]");
Console.WriteLine($"Título: [{title}], primeira unidade: {firstUnit}");
Console.WriteLine($"Título: {title.Length} unidades UTF-16");
Console.WriteLine($"Título: {Encoding.UTF8.GetByteCount(title)} bytes em UTF-8");

string composed = "é";
string decomposed = "e\u0301";
Console.WriteLine($"Comprimentos: {composed.Length} e {decomposed.Length}");
Console.WriteLine($"Iguais em comparação ordinal: {composed == decomposed}");
Console.WriteLine($"Iguais após normalização: {composed.Normalize() == decomposed.Normalize()}");
Console.WriteLine($"Elementos de texto em e + acento: {new StringInfo(decomposed).LengthInTextElements}");
```

```bash
# dev
dotnet run --file laboratorio/02b-texto.cs
```

`Café 📚` tem sete unidades UTF-16 e dez bytes em UTF-8. `é` e `e\u0301` podem parecer iguais na tela, embora tenham comprimentos e sequências diferentes. `Normalize()` permite comparar as duas representações canônicas deste exemplo. `StringInfo` permite contar elementos de texto quando a intenção se aproxima dos caracteres percebidos pela pessoa. Para um limite de armazenamento em bytes, o cálculo precisa partir da codificação usada naquele armazenamento. [Codificação de caracteres em .NET](https://learn.microsoft.com/en-us/dotnet/standard/base-types/character-encoding-introduction)

## Entrada inválida e regra de estoque

Agora a CLI recebe uma quantidade. `bool` representa `true` ou `false`. Em C#, a condição de um `if` é booleana. Uma quantidade positiva é expressa com `requested > 0`. `==` compara valores e `=` atribui um valor. `!` inverte uma condição, `&&` combina duas condições que precisam ser verdadeiras e `||` combina condições das quais basta uma ser verdadeira.

**Arquivo `src/Circula.Cli/Program.cs`**

```csharp
using System.Globalization;

const string title = "O mapa da lua";
const int available = 1;

if (args.Length > 1)
{
    Console.Error.WriteLine("Informe, no máximo, uma quantidade.");
    return 2;
}

string quantityText = args.Length == 0 ? "1" : args[0];

if (!int.TryParse(quantityText, NumberStyles.Integer, CultureInfo.InvariantCulture, out int requested)
    || requested <= 0)
{
    Console.Error.WriteLine("Informe uma quantidade inteira positiva.");
    return 2;
}

if (requested > available)
{
    Console.WriteLine($"Exemplares insuficientes para {title}.");
    return 1;
}

int remaining = available - requested;
Console.WriteLine($"Separado para empréstimo: {title}. Restam {remaining}.");
return 0;
```

A expressão `condição ? valorA : valorB` avalia só o lado escolhido. Sem argumentos, usamos o texto `"1"` sem acessar o índice zero. `TryParse` devolve um booleano que indica se a conversão deu certo e escreve o inteiro pelo parâmetro `out`. Ele aceita aqui o estilo inteiro, com sinal e espaços externos, usando a cultura invariável para que a entrada do laboratório tenha a mesma interpretação em diferentes máquinas. `Parse` lançaria uma exceção para uma entrada fora do formato ou da faixa. Preferimos `TryParse` porque esses casos fazem parte do uso normal da CLI.

O `||` aplica curto-circuito. Se a conversão falha, a primeira parcela, `!int.TryParse(...)`, já é verdadeira. A comparação `requested <= 0` só roda após uma conversão bem-sucedida. Na condição com `&&`, a direita só roda se a esquerda for verdadeira. Assim, `args.Length > 0 && args[0] == "1"` consulta a primeira posição somente quando ela existe. [Operadores booleanos](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/boolean-logical-operators) · [Int32.TryParse](https://learn.microsoft.com/en-us/dotnet/api/system.int32.tryparse)

## Confira o contrato da CLI

Faça uma previsão por linha. No Bash, rode cada comando separadamente e use `echo $?` imediatamente depois. Se colar o bloco inteiro de uma vez, verá só o código da última chamada. Use um terminal interativo sem `set -e` para observar também as recusas.

```bash
# dev
dotnet run --project src/Circula.Cli
dotnet run --project src/Circula.Cli -- 2
dotnet run --project src/Circula.Cli -- 0
dotnet run --project src/Circula.Cli -- abc
dotnet run --project src/Circula.Cli -- 2147483648
dotnet run --project src/Circula.Cli -- 1 2
```

| Argumento | Última decisão alcançada | Saída do processo |
| --- | --- | --- |
| Nenhum | Usa 1 e separa o exemplar | `0` |
| `2` | A entrada é válida e falta estoque | `1` |
| `0` | A conversão funciona e a quantidade falha na regra de positividade | `2` |
| `abc` ou `2147483648` | A conversão falha por formato ou por intervalo | `2` |
| `1 2` | Há argumentos demais, antes de qualquer conversão | `2` |

O código `0` indica sucesso, `1` indica uma quantidade válida que supera o saldo e `2` indica que a entrada foi recusada. O separador `--` envia os argumentos seguintes para a aplicação. Diagnósticos de entrada vão para `Console.Error` e as respostas de negócio aqui vão para a saída padrão. Cada comando inicia um novo processo e começa com o saldo original.

### O mesmo erro chega à máquina?

No terminal da máquina, repita a entrada inválida. Compare com a linha de `abc` na tabela.

```bash
# Máquina
docker compose exec dev dotnet run --project src/Circula.Cli -- abc
echo $?
./m cli abc
echo $?
```

Espere `2` nas duas tentativas. `./m cli` já inclui o separador `--`. O processo do Circula recusou a entrada, o Compose devolveu o resultado e o script terminou com o mesmo código. Essa propriedade vai permitir que uma falha de teste interrompa uma automação.

## Exercício

Experimente `./m cli " 1 "` e depois `./m cli "1,0"`. Confira o retorno com `echo $?` logo após cada comando. Se você passar `--` outra vez, a aplicação receberá dois argumentos e vai parar antes de tentar a conversão. Preveja a resposta de cada argumento com as regras de parsing escolhidas. Compare também o que ocorre se você trocar temporariamente `||` por `&&` na validação e passar `0`. Restaure a condição antes de iniciar [métodos e repetição](03%20-%20Metodos%20e%20repeticao.md).

## Que pedido passou sem querer?

No ensaio anterior, separe o resultado da conversão da decisão de aceitar o pedido. O que acontece com zero?

**Resposta comentada.** `" 1 "` vira 1 e `"1,0"` não é um inteiro no formato escolhido. Já `"0"` é um inteiro perfeitamente legível. Com `&&`, o primeiro lado da rejeição é falso e o segundo sequer é avaliado. O programa deixa passar o zero. Restaure `||` e compare `0` e `2` com o saldo de um exemplar. Zero viola a exigência de quantidade positiva e a CLI devolve 2. O pedido de dois é válido, mas ultrapassa o saldo e a CLI devolve 1. No capítulo 3, observe quais recusas permitem continuar a fila e quais interrompem a execução.
