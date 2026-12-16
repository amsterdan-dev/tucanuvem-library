using System.Reflection;
using Shop.Application.Checkout;
using Shop.Application.Ordering;
using Shop.Domain.Ordering;

namespace Shop.Tests;

public sealed class ArchitectureTests
{
    [Fact]
    public void DomainDependsOnlyOnTheRuntime() =>
        Assert.Empty(ProjectAndFrameworkReferences(typeof(Order).Assembly));

    [Fact]
    public void CheckoutAndOrderLifecycleDependOnlyOnTheDomainAndRuntime()
    {
        var application = typeof(PlaceOrder).Assembly;
        Assert.Same(application, typeof(OrderLifecycle).Assembly);
        Assert.Equal(["Shop.Domain"], ProjectAndFrameworkReferences(application));
    }

    private static string[] ProjectAndFrameworkReferences(Assembly assembly) => assembly.GetReferencedAssemblies()
        .Select(reference => reference.Name!)
        .Where(name => name.StartsWith("System.Net.", StringComparison.Ordinal) ||
            (name != "netstandard" && name != "mscorlib" && !name.StartsWith("System.", StringComparison.Ordinal)))
        .Order(StringComparer.Ordinal).ToArray();
}
