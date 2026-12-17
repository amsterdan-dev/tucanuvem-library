# 14. Uma dependência que compila

Um colega quer consultar o rastreio antes de tentar de novo. Dentro de `Desk.Send` ele cria um `HttpClient`. Ainda nem escreveu a requisição. A compilação passa e a suíte também. Você prefere descobrir a nova dependência agora ou quando o teste de unidade precisar de rede?

A decisão da equipe é pequena o bastante para caber em uma frase. **Desk e Postage podem calcular e coordenar, mas as chamadas HTTP, ao servidor web e ao PostgreSQL devem ficar nos adaptadores.** O balcão já conhece `ICarrier`. O registro das implementações no início da aplicação pode mudar sem que o preço aprenda a abrir uma conexão.

## Escolha o indício que vai reprovar a mudança

Uma busca por `using` encontraria importações sem uso e perderia nomes escritos por extenso. Uma inspeção dos pacotes reprovaria a aplicação inteira porque `PgCarrier` precisa do Npgsql. Queremos inspecionar chamadas que o compilador colocou no corpo dos métodos de duas classes.

**Em `tests/Checks/Checks.csproj`, substitua**

```xml
    <PackageReference Include="Microsoft.Extensions.TimeProvider.Testing" Version="10.11.1" />
  </ItemGroup>
```

**Por**

```xml
    <PackageReference Include="Microsoft.Extensions.TimeProvider.Testing" Version="10.11.1" />
    <PackageReference Include="Mono.Cecil" Version="0.11.6" />
  </ItemGroup>
```

A biblioteca [Mono.Cecil](https://github.com/jbevain/cecil) permite ler o módulo compilado. Uma instrução para construir um objeto contém uma referência ao construtor, assim como uma chamada contém uma referência ao método. Podemos procurar o espaço de nomes do tipo que declara esse membro.

**Arquivo `tests/Checks/ArchitectureTests.cs`**

```csharp
using Mono.Cecil;
using Shipping;
using Xunit;

public class ArchitectureTests
{
    [Fact]
    public void RegrasNaoChamamTransporteNemBancoDiretamente()
    {
        using var module = ModuleDefinition.ReadModule(typeof(Desk).Assembly.Location);
        var forbidden = new[] { "System.Net.Http", "Npgsql", "Microsoft.AspNetCore" };
        var violations =
            from rule in new[] { typeof(Desk), typeof(Postage) }
            from type in Tree(module.GetType(rule.FullName!))
            from method in type.Methods
            where method.HasBody
            from instruction in method.Body.Instructions
            let member = instruction.Operand as MethodReference
            where member != null
            let ns = member.DeclaringType.Namespace
            where forbidden.Any(p => ns == p || ns.StartsWith(p + ".", StringComparison.Ordinal))
            select $"{method.FullName} -> {member.FullName}";
        var report = string.Join(Environment.NewLine, violations);
        Assert.True(report.Length == 0, report);
    }

    private static IEnumerable<TypeDefinition> Tree(TypeDefinition type)
    {
        yield return type;
        foreach (var nested in type.NestedTypes.SelectMany(Tree))
            yield return nested;
    }
}
```

A consulta começa em `typeof(Desk)` e `typeof(Postage)`. `Tree` visita também tipos internos. Isso importa quando o compilador move parte de uma função local ou de um método assíncrono para um tipo auxiliar. O ponto no prefixo impede que uma biblioteca chamada `NpgsqlExtra` entre por engano na lista. Em caso de erro queremos ler origem e destino, por isso a asserção recebe todas as violações.

```bash
# Máquina
docker compose exec dev dotnet build tests/Checks -warnaserror
docker compose exec dev dotnet test --project tests/Checks --filter-class ArchitectureTests --minimum-expected-tests 1
./m test
```

## Exercício · Faça o compilador e a equipe discordarem

Logo no início do corpo de `Send` em uma cópia, acrescente uma linha.

```csharp
using var http = new System.Net.Http.HttpClient();
```

```bash
# Máquina
./m build -warnaserror
./m only RetryTests
./m only ArchitectureTests
```

**Resposta comentada.** A construção é válida e o número de etiquetas continua certo. A terceira execução deve apontar de `Send` para o construtor de `HttpClient`. Remova a linha e confira os 37 testes. A checagem permite a chamada a `ICarrier.Issue` porque o tipo que a declara pertence a `Shipping`. A resolução concreta pelo contêiner de injeção é outra questão.

## Onde a regra termina

Um campo de tipo proibido sem chamada, um nome carregado por reflexão e uma chamada indireta por uma classe nossa podem escapar. Inversamente, uma referência a um método pode aparecer no código compilado sem que aquele caminho seja executado em produção. Anote essas limitações junto da decisão. Se a fronteira ganhar dezenas de classes, movê-la para um projeto com referências próprias pode impedir parte dos desvios já na compilação.

**A seguir** · [O que aparece depois do clique](15%20-%20O%20que%20aparece%20depois%20do%20clique.md)
