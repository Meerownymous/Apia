using Apia.Rules.Types;
using Microsoft.CodeAnalysis;
using Xunit;

namespace Apia.Rules.Tests.Types;

public sealed class PublicMemberRuleTests
{
    [Fact]
    public void Rule_ReportsAGetter() =>
        Assert.Contains(
            "APIA1010",
            new ReportedIds(
                new PublicMemberRule(),
                "public sealed class Person(string name) { public string Name { get; } = name; }"
            )
        );

    [Fact]
    public void Rule_ReportsAMethodNoInterfaceDefines() =>
        Assert.Contains(
            "APIA1010",
            new ReportedIds(
                new PublicMemberRule(),
                "public sealed class Person : System.IDisposable { public void Dispose() { } public void Greet() { } }"
            )
        );

    [Fact]
    public void Rule_ReportsAPublicField() =>
        Assert.Contains(
            "APIA1010",
            new ReportedIds(new PublicMemberRule(), "public sealed class Person { public int Age; }")
        );

    [Fact]
    public void Rule_ReportsASetter() =>
        Assert.Contains(
            "APIA1010",
            new ReportedIds(
                new PublicMemberRule(),
                "public sealed class Person { public string Name { get; set; } = \"Ada\"; }"
            )
        );

    [Fact]
    public void Rule_ReportsAPublicStaticMethod() =>
        Assert.Contains(
            "APIA1010",
            new ReportedIds(new PublicMemberRule(), "public sealed class Person { public static string Greeting() => \"Hello\"; }")
        );

    [Fact]
    public void Rule_ReportsAPublicStaticMethodBesideAnExtensionMethod() =>
        Assert.Contains(
            "APIA1010",
            new ReportedIds(
                new PublicMemberRule(),
                "public static class WordSmarts { public static int Length(this string word) => 0; public static string Greeting() => \"Hello\"; }"
            )
        );

    [Fact]
    public void Rule_ReportsAPropertyOfAnInterface() =>
        Assert.Contains(
            "APIA1010",
            new ReportedIds(new PublicMemberRule(), "public interface INamed { string Name { get; } }")
        );

    [Fact]
    public void Rule_ReportsAComputedPropertyOfARecord() =>
        Assert.Contains(
            "APIA1010",
            new ReportedIds(new PublicMemberRule(), "public sealed record Age(int Years) { public int Months => Years * 12; }")
        );

    [Fact]
    public void Rule_PassesWhatAnInterfaceDefines() =>
        Assert.Empty(
            new ReportedIds(
                new PublicMemberRule(),
                "public sealed class Person(System.IDisposable inner) : System.IDisposable { public void Dispose() => inner.Dispose(); }"
            )
        );

    [Fact]
    public void Rule_PassesAnOverride() =>
        Assert.Empty(
            new ReportedIds(new PublicMemberRule(), "public sealed class Person { public override string ToString() => \"Ada\"; }")
        );

    [Fact]
    public void Rule_PassesTheValuesOfARecord() =>
        Assert.Empty(
            new ReportedIds(new PublicMemberRule(), "public sealed record Person(string Name);")
        );

    [Fact]
    public void Rule_PassesATest() =>
        Assert.Empty(
            new ReportedIds(new PublicMemberRule(), "public sealed class PersonTests { [Xunit.Fact] public void Greets() { } }")
        );

    [Fact]
    public void Rule_PassesAnExtensionMethod() =>
        Assert.Empty(
            new ReportedIds(new PublicMemberRule(), "public static class WordSmarts { public static int Length(this string word) => 0; }")
        );

    [Fact]
    public void Rule_Fails() =>
        Assert.Equal(
            DiagnosticSeverity.Error,
            new PublicMemberRule().SupportedDiagnostics[0].DefaultSeverity
        );
}
