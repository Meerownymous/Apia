using Apia.Rules.Types;
using Microsoft.CodeAnalysis;
using Xunit;

namespace Apia.Rules.Tests.Types;

public sealed class TypeDocumentationRuleTests
{
    [Fact]
    public void Rule_ReportsAPublicClassWithoutDocComment() =>
        Assert.Contains(
            "APIA1014",
            new ReportedIds(new TypeDocumentationRule(), "public sealed class Person : System.IDisposable { public void Dispose() { } }")
        );

    [Fact]
    public void Rule_ReportsAPublicInterfaceWithoutDocComment() =>
        Assert.Contains(
            "APIA1014",
            new ReportedIds(new TypeDocumentationRule(), "public interface IPerson { void Greet(); }")
        );

    [Fact]
    public void Rule_ReportsAPublicRecordWithoutDocComment() =>
        Assert.Contains(
            "APIA1014",
            new ReportedIds(new TypeDocumentationRule(), "public sealed record Person(string Name);")
        );

    [Fact]
    public void Rule_ReportsAPublicTypeNestedInADocumentedType() =>
        Assert.Contains(
            "APIA1014",
            new ReportedIds(
                new TypeDocumentationRule(),
                """
                /// <summary>A person.</summary>
                public sealed class Person
                {
                    public sealed record Wish(string Name);
                }
                """
            )
        );

    [Fact]
    public void Rule_PassesATypeWithADocComment() =>
        Assert.Empty(
            new ReportedIds(
                new TypeDocumentationRule(),
                """
                /// <summary>A person.</summary>
                public sealed record Person(string Name);
                """
            )
        );

    [Fact]
    public void Rule_PassesATestClass() =>
        Assert.Empty(
            new ReportedIds(new TypeDocumentationRule(), "public sealed class PersonTests { [Xunit.Fact] public void Greets() { } }")
        );

    [Fact]
    public void Rule_PassesATypeNestedInAPrivateType() =>
        Assert.Empty(
            new ReportedIds(
                new TypeDocumentationRule(),
                """
                /// <summary>A person.</summary>
                public sealed class Person
                {
                    private sealed class Name { public sealed class Initial { } }
                }
                """
            )
        );

    [Fact]
    public void Rule_Fails() =>
        Assert.Equal(
            DiagnosticSeverity.Error,
            new TypeDocumentationRule().SupportedDiagnostics[0].DefaultSeverity
        );
}
