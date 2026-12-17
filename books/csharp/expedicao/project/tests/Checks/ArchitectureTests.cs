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
