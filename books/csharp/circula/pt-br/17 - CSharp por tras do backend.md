# 17. A linguagem por trás do backend

Quando copiamos uma ficha, podemos querer duas coisas diferentes. Uma fotografia para guardar como recibo ou outro caminho para chegar à mesma ficha. Antes de rever os recursos de C#, decida em qual desses casos mudar a segunda variável deveria afetar a primeira.

## Mapa do capítulo

- Revisitar generics, interfaces, records e nulabilidade.
- Relacionar o gerenciamento de memória a latência e recursos externos.
- Testar sintaxe do C# 14 num arquivo independente com o SDK do .NET 10.

## O que usar para representar um conceito

Um `record` ajuda a expressar dados com igualdade por valor e pode ter membros e validações próprios. Uma classe com métodos e setters privados representa bem um objeto cuja identidade e transições importam. Um `struct` tem semântica de cópia por valor, então pense no custo e no efeito de cópia antes de escolher um tipo grande ou mutável. Se um valor é usado através da interface ou como `object`, algumas conversões de value types podem fazer *boxing*, criando uma representação como objeto. Coleções genéricas como `List<int>` preservam o tipo e normalmente evitam esse boxing em seus métodos tipados.

Interface e classe abstrata resolvem perguntas diferentes. Uma interface expressa capacidade ou contrato e permite implementar outros contratos ao mesmo tempo. Uma classe abstrata também pode concentrar estado e uma implementação comum. Em Circula introduzimos interfaces para substituir armazenamento sem levar EF Core para a aplicação, não porque todo tipo precisa de um correspondente `I...`. O código que constrói um `Book` pode usar diretamente a classe do domínio.

Genéricos permitem preservar tipos em APIs de coleção e de execução assíncrona. `Task<LoanReceipt?>` diz que a operação pode recuperar um recibo ou obter ausência. O `?` é informação para análise estática em tipos de referência. Uma desserialização ou um método mal documentado ainda pode fornecer valores fora das expectativas. Por isso a borda valida dados externos. Evite transformar o supressor `!` em costume para contornar diagnósticos.

## Veja uma cópia causada por boxing

Se encerrou a bancada, use `docker compose up -d dev` e `docker compose exec dev bash` na máquina. Os dois programas deste apêndice usam apenas o SDK do container.

**Arquivo `laboratorio/boxing.cs`**

```csharp
int count = 2;
object boxed = count;
object anotherBox = count;
count++;

Console.WriteLine($"Variável: {count}, valor guardado: {(int)boxed}");
Console.WriteLine($"Mesmo objeto: {ReferenceEquals(boxed, anotherBox)}");
Console.WriteLine($"Mesmo valor: {boxed.Equals(anotherBox)}");
```

```bash
# dev
dotnet run --file laboratorio/boxing.cs
```

A variável passa a valer `3`. Cada conversão original para `object` guardou uma cópia de `2` em um objeto distinto. Por isso, a comparação de referências devolve `False`, e a comparação dos valores guardados devolve `True`. Um cast de `boxed` para `int` extrai o valor. Essa é uma razão para usar uma coleção genérica como `List<int>` ao armazenar muitos valores inteiros. A coleção trabalha diretamente com o tipo do elemento.

Na máquina, repita a experiência com `./m dotnet run --file laboratorio/boxing.cs`. Preveja qual comparação mudaria se você trocasse `object anotherBox = count;` por `object anotherBox = boxed;`. Teste e restaure a linha original.

## Recursos liberados em momentos diferentes

O GC recupera memória gerenciada quando objetos ficam inalcançáveis. Conexões de banco, handles de arquivos e sockets são recursos externos à memória gerenciada. Use `using` e `await using` para liberar recursos que implementam `IDisposable` ou `IAsyncDisposable`. No ASP.NET Core, o request scope descarta serviços scoped que criou. Um serviço singleton que retém um objeto por acidente pode manter vivos todos os objetos alcançados a partir dele e, se o objeto for scoped, o tempo de vida ficou incoerente.

Uma API com muitos dados pode alocar objetos por requisição. Priorize reduzir o número de linhas e colunas antes de otimizar a representação de cada campo. `Span<T>` e `ReadOnlySpan<T>` oferecem visões de memória, úteis quando a medição mostra cópias excessivas. Por serem tipos com restrições especiais de uso, eles não podem ser guardados livremente em classes nem permanecer vivos através de um `await`. Para o Circula, arrays de páginas pequenas e DTOs dão um custo previsível.

## Uma experiência com C# 14

Execute este exemplo em `dev`, a partir de `/work`. Guarde o arquivo em `laboratorio/`, fora de `src/`, para observar recursos de linguagem sem misturar outro ponto de entrada à API. O SDK .NET 10 permite compilar uma *file-based app* sem criar um `.csproj` manual. Os projetos do Circula ainda têm referências, migrations e testes próprios, por isso usam projetos normais.

**Arquivo `laboratorio/csharp14.cs`**

```csharp
var shelf = new Shelf();
shelf.Label = "  infantil  ";

Shelf? missing = null;
missing?.Label = MakeLabel();

Console.WriteLine(shelf.Label.Printable);

static string MakeLabel()
{
    Console.WriteLine("O lado direito foi avaliado.");
    return "  juvenil  ";
}

sealed class Shelf
{
    public string Label
    {
        get;
        set => field = value.Trim();
    } = "";
}

static class ShelfText
{
    extension(string value)
    {
        public string Printable => $"[{value}]";
    }
}
```

```bash
# dev
dotnet run --file laboratorio/csharp14.cs
```

A saída tem uma linha, `[infantil]`. Troque `Shelf? missing = null;` por `Shelf? missing = shelf;`. Antes de rodar, decida se a última linha ainda será `[infantil]`. Agora `MakeLabel` avisa que foi chamado e a última linha vira `[juvenil]`. As duas variáveis apontam para a mesma instância. Volte a usar `null` para encerrar. `field` torna acessível o campo gerado pelo compilador para a propriedade. A atribuição condicional com `?.` só avalia a direita se o receptor existir. O membro de extensão oferece uma propriedade computada para strings nesse escopo. Ele não altera o layout do tipo `string` nem tem acesso a detalhes internos da classe. No aplicativo, use essa sintaxe quando melhorar a leitura. Um método estático comum também expressaria esse formato claramente.

O C# empregado aqui é o 14, padrão do target `net10.0`. C# 15 acompanha o .NET 11, que está em suporte em dezembro de 2026. Se quiser avaliar a migração, faça em um branch, atualize SDK e framework alvo com a matriz de suporte dos providers em mãos, confira o restore, e repita os testes e a publicação. Os projetos do livro usam a versão de linguagem inferida pelo framework. Assim, todos os capítulos compilam com a mesma base.

[Novidades do C# 14](https://learn.microsoft.com/dotnet/csharp/whats-new/csharp-14) · [File-based apps](https://learn.microsoft.com/dotnet/core/sdk/file-based-apps) · [Versões de linguagem do C#](https://learn.microsoft.com/dotnet/csharp/language-reference/configure-language-version)
