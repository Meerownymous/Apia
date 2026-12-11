using Apia.Rules.Testing;
using Microsoft.CodeAnalysis;
using Xunit;

namespace Apia.Rules.Tests.Testing;

public sealed class TestClassRuleTests
{
    [Theory]
    [InlineData("public sealed class PersonTests { [Xunit.Fact] public void Greets() { } private int count; }")]
    [InlineData("public sealed class PersonTests { [Xunit.Fact] public void Greets() { } private void Prepare() { } }")]
    [InlineData("public sealed class PersonTests { [Xunit.Fact] public void Greets() { } private string Name => \"Ada\"; }")]
    [InlineData("public sealed class PersonTests { public PersonTests() { } [Xunit.Fact] public void Greets() { } }")]
    [InlineData("public sealed class PersonTests(string name) { [Xunit.Fact] public void Greets() { } }")]
    [InlineData("public sealed class PersonTests { [Xunit.Fact] public void Greets() { } public sealed record Wish(int Id); }")]
    [InlineData("public sealed class PersonTests { [Xunit.Fact] public void Greets() { } public static int Prepare() => 1; }")]
    [InlineData("public sealed class PersonTests { [Xunit.Fact] public void Greets() { } private static readonly int Count = 1; }")]
    public void Rule_ReportsAMemberThatIsNoTest(string snippet) =>
        Assert.Contains(
            "APIA5001",
            new ReportedIds(new TestClassRule(), snippet)
        );

    [Theory]
    [InlineData("public sealed class PersonTests { [Xunit.Fact] public void Greets() { } }")]
    [InlineData("public sealed class PersonTests { [Xunit.Theory, Xunit.InlineData(1)] public void Greets(int age) { } }")]
    [InlineData("public sealed class PersonTests { [Xunit.Fact] public void Greets() => Name(); private static string Name() => \"Ada\"; }")]
    [InlineData("public sealed class PersonTests { [Xunit.Fact] public void Greets() { } private sealed record Wish(int Id); }")]
    [InlineData("public sealed class PersonTests { [Xunit.Fact] public void Greets() { } private const int AGE_YEARS = 36; }")]
    [InlineData("public sealed class Person { private int age; private void Greet() { } }")]
    public void Rule_PassesATestClassThatHoldsTestsAndTheirHelpers(string snippet) =>
        Assert.Empty(
            new ReportedIds(new TestClassRule(), snippet)
        );

    [Fact]
    public void Rule_Fails() =>
        Assert.Equal(
            DiagnosticSeverity.Error,
            new TestClassRule().SupportedDiagnostics[0].DefaultSeverity
        );
}
