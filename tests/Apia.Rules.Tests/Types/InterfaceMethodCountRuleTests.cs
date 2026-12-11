using Apia.Rules.Types;
using Microsoft.CodeAnalysis;
using Xunit;

namespace Apia.Rules.Tests.Types;

public sealed class InterfaceMethodCountRuleTests
{
    [Fact]
    public void Rule_ReportsAnInterfaceWithSixMethods() =>
        Assert.Contains(
            "APIA1013",
            new ReportedIds(
                new InterfaceMethodCountRule(),
                "public interface IPerson { void A(); void B(); void C(); void D(); void E(); void F(); }"
            )
        );

    [Fact]
    public void Rule_CountsGenericMethods() =>
        Assert.Contains(
            "APIA1013",
            new ReportedIds(
                new InterfaceMethodCountRule(),
                "public interface IPerson { void A<T>(); void B<T>(); void C<T>(); void D<T>(); void E<T>(); void F<T>(); }"
            )
        );

    [Fact]
    public void Rule_PassesAnInterfaceWithFiveMethods() =>
        Assert.Empty(
            new ReportedIds(
                new InterfaceMethodCountRule(),
                "public interface IPerson { void A(); void B(); void C(); void D(); void E(); }"
            )
        );

    [Fact]
    public void Rule_PassesAnInterfaceWithOneMethod() =>
        Assert.Empty(
            new ReportedIds(new InterfaceMethodCountRule(), "public interface IPerson { void A(); }")
        );

    [Fact]
    public void Rule_PassesAClassWithSixMethods() =>
        Assert.Empty(
            new ReportedIds(
                new InterfaceMethodCountRule(),
                "public sealed class Person { void A() { } void B() { } void C() { } void D() { } void E() { } void F() { } }"
            )
        );

    [Fact]
    public void Rule_Fails() =>
        Assert.Equal(
            DiagnosticSeverity.Error,
            new InterfaceMethodCountRule().SupportedDiagnostics[0].DefaultSeverity
        );
}
