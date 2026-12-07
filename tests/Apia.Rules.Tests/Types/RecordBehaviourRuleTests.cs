using Apia.Rules.Types;
using Microsoft.CodeAnalysis;
using Xunit;

namespace Apia.Rules.Tests.Types;

public sealed class RecordBehaviourRuleTests
{
    [Fact]
    public void Rule_ReportsARecordWithAMethod() =>
        Assert.Contains(
            "APIA1009",
            new ReportedIds(
                new RecordBehaviourRule(),
                "public sealed record Person(string Given) { public string Name() => Given; }"
            )
        );

    [Fact]
    public void Rule_ReportsARecordWithAComputedProperty() =>
        Assert.Contains(
            "APIA1009",
            new ReportedIds(
                new RecordBehaviourRule(),
                "public sealed record Person(string Given) { public string Shouted => Given.ToUpper(); }"
            )
        );

    [Fact]
    public void Rule_ReportsARecordThatAnswersAnInterface() =>
        Assert.Contains(
            "APIA1009",
            new ReportedIds(
                new RecordBehaviourRule(),
                """
                public interface IName { string Name(); }
                public sealed record Person(string Given) : IName { string IName.Name() => Given; }
                """
            )
        );

    [Fact]
    public void Rule_PassesARecordOfValues() =>
        Assert.Empty(
            new ReportedIds(new RecordBehaviourRule(), "public sealed record Person(string Given);")
        );

    [Fact]
    public void Rule_PassesAClassWithBehaviour() =>
        Assert.Empty(
            new ReportedIds(new RecordBehaviourRule(), "public sealed class Person { public string Name() => \"Ada\"; }")
        );

    [Fact]
    public void Rule_Warns() =>
        Assert.Equal(
            DiagnosticSeverity.Warning,
            new RecordBehaviourRule().SupportedDiagnostics[0].DefaultSeverity
        );
}
