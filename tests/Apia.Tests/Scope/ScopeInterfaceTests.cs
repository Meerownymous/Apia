using Apia.Memory.Scope;
using Xunit;

namespace Apia.Tests.Scope;

/// <summary>The scope interface: four members, each stated by the scope itself.</summary>
public sealed class ScopeInterfaceTests
{
    [Fact]
    public void Scope_CarriesNoImplementation() =>
        Assert.Empty(
            typeof(IScope<>).GetMethods().Where(rule => !rule.IsAbstract).Select(rule => rule.Name)
        );
}
