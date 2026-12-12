using Apia.Rules.Flow;
using Microsoft.CodeAnalysis;
using Xunit;

namespace Apia.Rules.Tests.Flow;

public sealed class SingleReturnRuleTests
{
    [Fact]
    public void Rule_ReportsAGuardBeforeTheReturn() =>
        Assert.Contains(
            "APIA3001",
            new ReportedIds(
                new SingleReturnRule(),
                "public class Sign { public int Of(int n) { if (n < 0) return -1; return 1; } }"
            )
        );

    [Fact]
    public void Rule_ReportsABareReturnBesideAnother() =>
        Assert.Contains(
            "APIA3001",
            new ReportedIds(
                new SingleReturnRule(),
                "public class Sign { public void Show(int n) { if (n < 0) return; if (n > 0) return; } }"
            )
        );

    [Fact]
    public void Rule_ReportsASecondReturnInALambda() =>
        Assert.Contains(
            "APIA3001",
            new ReportedIds(
                new SingleReturnRule(),
                "public class Sign { public System.Func<int, int> Of() => n => { if (n < 0) return -1; return 1; }; }"
            )
        );

    [Fact]
    public void Rule_PassesOneReturn() =>
        Assert.Empty(
            new ReportedIds(
                new SingleReturnRule(),
                "public class Sign { public int Of(int n) { var m = n; return m < 0 ? -1 : 1; } }"
            )
        );

    [Fact]
    public void Rule_PassesALambdaWithItsOwnReturn() =>
        Assert.Empty(
            new ReportedIds(
                new SingleReturnRule(),
                "public class Sign { public int Of() { System.Func<int> one = () => { return 1; }; return one(); } }"
            )
        );

    [Fact]
    public void Rule_ReportsASecondYieldReturn() =>
        Assert.Contains(
            "APIA3001",
            new ReportedIds(
                new SingleReturnRule(),
                "public class Two { public System.Collections.Generic.IEnumerable<int> Ones() { yield return 1; yield return 1; } }"
            )
        );

    [Fact]
    public void Rule_PassesOneYieldReturnInALoop() =>
        Assert.Empty(
            new ReportedIds(
                new SingleReturnRule(),
                "public class Two { public System.Collections.Generic.IEnumerable<int> Ones() { for (var n = 0; n < 2; n++) yield return 1; } }"
            )
        );

    [Fact]
    public void Rule_Warns() =>
        Assert.Equal(
            DiagnosticSeverity.Warning,
            new SingleReturnRule().SupportedDiagnostics[0].DefaultSeverity
        );
}
