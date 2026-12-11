using Apia.Rules.Types;
using Microsoft.CodeAnalysis;
using Xunit;

namespace Apia.Rules.Tests.Types;

public sealed class MemberDocumentationRuleTests
{
    [Fact]
    public void Rule_ReportsAnInterfaceMethodWithoutDocComment() =>
        Assert.Contains(
            "APIA1015",
            new ReportedIds(
                new MemberDocumentationRule(),
                """
                /// <summary>A person.</summary>
                public interface IPerson { void Greet(); }
                """
            )
        );

    [Fact]
    public void Rule_ReportsAnExtensionMethodWithoutDocComment() =>
        Assert.Contains(
            "APIA1015",
            new ReportedIds(
                new MemberDocumentationRule(),
                """
                /// <summary>The smarts of a word.</summary>
                public static class WordSmarts { public static int Length(this string word) => word.Length; }
                """
            )
        );

    [Fact]
    public void Rule_PassesAnInterfaceMethodWithADocComment() =>
        Assert.Empty(
            new ReportedIds(
                new MemberDocumentationRule(),
                """
                /// <summary>A person.</summary>
                public interface IPerson
                {
                    /// <summary>Greets the caller.</summary>
                    void Greet();
                }
                """
            )
        );

    [Fact]
    public void Rule_PassesAnExtensionMethodWithADocComment() =>
        Assert.Empty(
            new ReportedIds(
                new MemberDocumentationRule(),
                """
                /// <summary>The smarts of a word.</summary>
                public static class WordSmarts
                {
                    /// <summary>The number of letters of the word.</summary>
                    public static int Length(this string word) => word.Length;
                }
                """
            )
        );

    [Fact]
    public void Rule_PassesAMemberItsInterfaceDocuments() =>
        Assert.Empty(
            new ReportedIds(
                new MemberDocumentationRule(),
                """
                /// <summary>A person.</summary>
                public interface IPerson
                {
                    /// <summary>Greets the caller.</summary>
                    void Greet();
                }
                /// <summary>Ada.</summary>
                public sealed class Ada : IPerson { public void Greet() { } }
                """
            )
        );

    [Fact]
    public void Rule_PassesAnOverride() =>
        Assert.Empty(
            new ReportedIds(
                new MemberDocumentationRule(),
                """
                /// <summary>Ada.</summary>
                public sealed class Ada { public override string ToString() => "Ada"; }
                """
            )
        );

    [Fact]
    public void Rule_PassesATest() =>
        Assert.Empty(
            new ReportedIds(new MemberDocumentationRule(), "public sealed class PersonTests { [Xunit.Fact] public void Greets() { } }")
        );

    [Fact]
    public void Rule_PassesAnInterfaceNestedInAPrivateType() =>
        Assert.Empty(
            new ReportedIds(
                new MemberDocumentationRule(),
                """
                /// <summary>Ada.</summary>
                public sealed class Ada { private interface IPerson { void Greet(); } }
                """
            )
        );

    [Fact]
    public void Rule_Fails() =>
        Assert.Equal(
            DiagnosticSeverity.Error,
            new MemberDocumentationRule().SupportedDiagnostics[0].DefaultSeverity
        );
}
