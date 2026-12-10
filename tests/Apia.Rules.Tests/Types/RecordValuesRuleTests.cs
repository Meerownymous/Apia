using Apia.Rules.Types;
using Microsoft.CodeAnalysis;
using Xunit;

namespace Apia.Rules.Tests.Types;

public sealed class RecordValuesRuleTests
{
    [Fact]
    public void Rule_ReportsARecordHoldingAnInterfaceOfTheCode() =>
        Assert.Contains(
            "APIA1011",
            new ReportedIds(
                new RecordValuesRule(),
                """
                public interface IStore { void Save(); }
                public sealed record Staged(IStore Store);
                """
            )
        );

    [Fact]
    public void Rule_ReportsARecordStructHoldingAnInterfaceOfTheCode() =>
        Assert.Contains(
            "APIA1011",
            new ReportedIds(
                new RecordValuesRule(),
                """
                public interface IStore { void Save(); }
                public readonly record struct Staged(IStore Store);
                """
            )
        );

    [Fact]
    public void Rule_ReportsAnInterfaceOfTheCodeAsAnElement() =>
        Assert.Contains(
            "APIA1011",
            new ReportedIds(
                new RecordValuesRule(),
                """
                using System.Collections.Generic;
                public interface IStore { void Save(); }
                public sealed record Staged(IReadOnlyList<IStore> Stores);
                """
            )
        );

    [Fact]
    public void Rule_ReportsAnInterfaceOfTheCodeInAnArray() =>
        Assert.Contains(
            "APIA1011",
            new ReportedIds(
                new RecordValuesRule(),
                """
                public interface IStore { void Save(); }
                public sealed record Staged(IStore[] Stores);
                """
            )
        );

    [Fact]
    public void Rule_ReportsADeclaredPropertyOfAnInterfaceOfTheCode() =>
        Assert.Contains(
            "APIA1011",
            new ReportedIds(
                new RecordValuesRule(),
                """
                public interface IStore { void Save(); }
                public sealed record Staged { public IStore Store { get; init; } = default!; }
                """
            )
        );

    [Fact]
    public void Rule_PassesTheReadOnlyCollectionsOfTheSystem() =>
        Assert.Empty(
            new ReportedIds(
                new RecordValuesRule(),
                """
                using System;
                using System.Collections.Generic;
                public sealed record Writes(IReadOnlyDictionary<Guid, string> Saved, IReadOnlySet<Guid> Removed);
                """
            )
        );

    [Fact]
    public void Rule_PassesAClassHoldingAnInterfaceOfTheCode() =>
        Assert.Empty(
            new ReportedIds(
                new RecordValuesRule(),
                """
                public interface IStore { void Save(); }
                public sealed class Staged(IStore store) : IStore { public void Save() => store.Save(); }
                """
            )
        );

    [Fact]
    public void Rule_Fails() =>
        Assert.Equal(
            DiagnosticSeverity.Error,
            new RecordValuesRule().SupportedDiagnostics[0].DefaultSeverity
        );
}
