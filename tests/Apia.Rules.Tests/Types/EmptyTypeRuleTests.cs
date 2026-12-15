using Apia.Rules.Types;
using Microsoft.CodeAnalysis;
using Xunit;

namespace Apia.Rules.Tests.Types;

public sealed class EmptyTypeRuleTests
{
    [Fact]
    public void Rule_ReportsARecordStructWithoutData() =>
        Assert.Contains(
            "APIA1008",
            new ReportedIds(new EmptyTypeRule(), "public readonly record struct Deleted;")
        );

    [Fact]
    public void Rule_ReportsAClassWithoutMembers() =>
        Assert.Contains(
            "APIA1008",
            new ReportedIds(new EmptyTypeRule(), "public sealed class Nothing { }")
        );

    [Fact]
    public void Rule_PassesARecordWithData() =>
        Assert.Empty(
            new ReportedIds(new EmptyTypeRule(), "public sealed record Deleted(string Id);")
        );

    [Fact]
    public void Rule_PassesAClassWithBehaviour() =>
        Assert.Empty(
            new ReportedIds(new EmptyTypeRule(), "public sealed class Person { public string Name() => \"Ada\"; }")
        );

    [Fact]
    public void Rule_PassesAClassThatInheritsFromABase() =>
        Assert.Empty(
            new ReportedIds(new EmptyTypeRule(), "public sealed class Refused : System.Exception;")
        );

    [Fact]
    public void Rule_PassesTheEmptyTermsOfAQuery() =>
        Assert.Empty(
            new ReportedIds(new EmptyTypeRule(), "public sealed class CountQuery { public int Count() => 0; public sealed record Terms; }")
        );

    [Fact]
    public void Rule_Warns() =>
        Assert.Equal(
            DiagnosticSeverity.Warning,
            new EmptyTypeRule().SupportedDiagnostics[0].DefaultSeverity
        );
}
