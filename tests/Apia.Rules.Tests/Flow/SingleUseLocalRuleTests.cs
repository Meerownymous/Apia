using Apia.Rules.Flow;
using Microsoft.CodeAnalysis;
using Xunit;

namespace Apia.Rules.Tests.Flow;

public sealed class SingleUseLocalRuleTests
{
    [Theory]
    [InlineData("public class Person { public int Age() { var years = 36; return years; } }")]
    [InlineData("public class Person { public int Age() { int years = 36; return years + 1; } }")]
    [InlineData("public class Person { public System.Func<int> Age() { var years = 36; return () => years; } }")]
    [InlineData("public class Person { public int Age(bool known) { if (known) { var years = 36; return years; } return 0; } }")]
    public void Rule_ReportsALocalDeclaredAndUsedInOnePlace(string snippet) =>
        Assert.Contains(
            "APIA3002",
            new ReportedIds(new SingleUseLocalRule(), snippet)
        );

    [Theory]
    [InlineData("public class Person { public int Age() { var years = 36; return years + years; } }")]
    [InlineData("public class Person { public int Age() { var years = 36; years = 37; return years; } }")]
    [InlineData("public class Person { public int Age() { var years = 36; return 1; } }")]
    [InlineData("public class Person { public int Age() { const int YEARS = 36; return YEARS; } }")]
    [InlineData("public class Person { public int Age() { using var stream = new System.IO.MemoryStream(); return 1; } }")]
    [InlineData("public class Person { public int Age(string text) { int.TryParse(text, out var years); return years; } }")]
    [InlineData("public class Person { public int Age() { var total = 0; foreach (var year in new[] { 1, 2 }) total += year; return total; } }")]
    public void Rule_PassesALocalThatIsUsedTwiceNamesNoUseOrIsNoDeclaration(string snippet) =>
        Assert.Empty(
            new ReportedIds(new SingleUseLocalRule(), snippet)
        );

    [Fact]
    public void Rule_Warns() =>
        Assert.Equal(
            DiagnosticSeverity.Warning,
            new SingleUseLocalRule().SupportedDiagnostics[0].DefaultSeverity
        );
}
