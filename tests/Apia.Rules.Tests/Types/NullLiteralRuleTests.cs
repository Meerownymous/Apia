using Apia.Rules.Types;
using Microsoft.CodeAnalysis;
using Xunit;

namespace Apia.Rules.Tests.Types;

public sealed class NullLiteralRuleTests
{
    [Theory]
    [InlineData("public class Person { public string Name() => null; }")]
    [InlineData("public class Person { public bool Unnamed(string name) => name is null; }")]
    [InlineData("public class Person { public bool Unnamed(string name) => name == null; }")]
    [InlineData("public class Person { public bool Named(string name) => name is not null; }")]
    [InlineData("public class Person { private readonly string name = null; }")]
    [InlineData("public class Person { public string Greet(string name = null) => name; }")]
    public void Rule_ReportsTheNullLiteral(string snippet) =>
        Assert.Contains(
            "APIA1016",
            new ReportedIds(new NullLiteralRule(), snippet)
        );

    [Theory]
    [InlineData("public class Person { public string Name(string name) => name ?? string.Empty; }")]
    [InlineData("public class Person { public int? Age() => default; }")]
    [InlineData("public class Person { public string Name() => \"null\"; }")]
    public void Rule_PassesWhatIsNoNullLiteral(string snippet) =>
        Assert.Empty(
            new ReportedIds(new NullLiteralRule(), snippet)
        );

    [Fact]
    public void Rule_PassesTheBorderOfAThirdPartyApiMarkedByAPragma() =>
        Assert.Empty(
            new ReportedIds(
                new NullLiteralRule(),
                """
                public class Person
                {
                    // System.Text.Json marks a property without a getter with null.
                    #pragma warning disable APIA1016
                    public bool Writable(System.Text.Json.Serialization.Metadata.JsonPropertyInfo member) => member.Get is not null;
                    #pragma warning restore APIA1016
                }
                """
            )
        );

    [Fact]
    public void Rule_Fails() =>
        Assert.Equal(
            DiagnosticSeverity.Error,
            new NullLiteralRule().SupportedDiagnostics[0].DefaultSeverity
        );

    [Fact]
    public void Rule_NamesThePragmaThatMarksTheBorder() =>
        Assert.Contains(
            "#pragma warning disable APIA1016",
            new NullLiteralRule()
                .SupportedDiagnostics[0]
                .MessageFormat
                .ToString()
        );
}
