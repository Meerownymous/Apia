using Apia.Rules.Testing;
using Microsoft.CodeAnalysis;
using Xunit;

namespace Apia.Rules.Tests.Testing;

public sealed class TestAssertionRuleTests
{
    [Theory]
    [InlineData("public sealed class PersonTests { [Xunit.Fact] public void Greets() { Xunit.Assert.True(true); Xunit.Assert.False(false); } }")]
    [InlineData("public sealed class PersonTests { [Xunit.Fact] public void Greets() { Xunit.Assert.Multiple(() => Xunit.Assert.True(true)); } }")]
    [InlineData("public sealed class PersonTests { [Xunit.Fact] public void Greets() { Xunit.Assert.Throws<System.Exception>(() => Xunit.Assert.True(true)); } }")]
    [InlineData("public sealed class PersonTests { [Xunit.Fact] public void Greets() { var failure = Xunit.Assert.Throws<System.Exception>(Failing); Xunit.Assert.Equal(\"Failed\", failure.Message); } private static void Failing() { throw new System.Exception(\"Failed\"); } }")]
    [InlineData("public sealed class PersonTests { [Xunit.Fact] public void Greets() { Xunit.Assert.True(true); Asserted(); } private static void Asserted() => Xunit.Assert.True(true); }")]
    [InlineData("public sealed class PersonTests { [Xunit.Fact] public void Greets() { Asserted(); Asserted(); } private static void Asserted() => Xunit.Assert.True(true); }")]
    [InlineData("public sealed class PersonTests { [Xunit.Fact] public void Greets() { Asserted(); Xunit.Assert.True(true); } private static void Asserted() { Deeper(); } private static void Deeper() => Xunit.Assert.True(true); }")]
    [InlineData("public sealed class PersonTests { [Xunit.Theory, Xunit.InlineData(1)] public void Greets(int age) { Xunit.Assert.True(true); Xunit.Assert.False(false); } }")]
    [InlineData("namespace Microsoft.CodeAnalysis.Testing { public static class AnalyzerVerifier { public static void VerifyAnalyzer() { } } } public sealed class PersonTests { [Xunit.Fact] public void Greets() { Microsoft.CodeAnalysis.Testing.AnalyzerVerifier.VerifyAnalyzer(); Xunit.Assert.True(true); } }")]
    public void Rule_ReportsATestThatAssertsMoreThanOnce(string snippet) =>
        Assert.Contains(
            "APIA5002",
            new ReportedIds(new TestAssertionRule(), snippet)
        );

    [Theory]
    [InlineData("public sealed class PersonTests { [Xunit.Fact] public void Greets() => Xunit.Assert.True(true); }")]
    [InlineData("public sealed class PersonTests { [Xunit.Fact] public void Greets() { var ada = 1; Xunit.Assert.Equal(1, ada); } }")]
    [InlineData("public sealed class PersonTests { [Xunit.Fact] public void Greets() => Asserted(); private static void Asserted() => Xunit.Assert.True(true); }")]
    [InlineData("public sealed class PersonTests { [Xunit.Fact] public void Greets() => Xunit.Assert.Throws<System.Exception>(Failing); private static void Failing() { throw new System.Exception(); } }")]
    [InlineData("namespace Microsoft.CodeAnalysis.Testing { public static class AnalyzerVerifier { public static void VerifyAnalyzer() { } } } public sealed class PersonTests { [Xunit.Fact] public void Greets() => Microsoft.CodeAnalysis.Testing.AnalyzerVerifier.VerifyAnalyzer(); }")]
    [InlineData("public sealed class PersonTests { [Xunit.Fact] public void Greets() => Xunit.Assert.Equal(\"Failed\", Xunit.Assert.Throws<System.Exception>(Failing).Message); private static void Failing() { throw new System.Exception(\"Failed\"); } }")]
    [InlineData("public sealed class PersonTests { [Xunit.Fact] public void Greets() => Xunit.Assert.Equal(1, Xunit.Assert.Single(new[] { 1 })); }")]
    [InlineData("public sealed class PersonTests { [Xunit.Fact] public void Greets() => Xunit.Assert.All(new[] { 1, 2 }, age => Xunit.Assert.True(age > 0)); }")]
    [InlineData("public sealed class PersonTests { [Xunit.Fact] public void Greets() => Xunit.Assert.Collection(new[] { 1, 2 }, first => Xunit.Assert.Equal(1, first), second => Xunit.Assert.Equal(2, second)); }")]
    [InlineData("public sealed class Person { public void Greet() { Xunit.Assert.True(true); Xunit.Assert.False(false); } }")]
    public void Rule_PassesATestThatAssertsOnce(string snippet) =>
        Assert.Empty(
            new ReportedIds(new TestAssertionRule(), snippet)
        );

    [Fact]
    public void Rule_Fails() =>
        Assert.Equal(
            DiagnosticSeverity.Error,
            new TestAssertionRule().SupportedDiagnostics[0].DefaultSeverity
        );
}
