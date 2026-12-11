using Apia.Rules.Flow;
using Microsoft.CodeAnalysis;
using Xunit;

namespace Apia.Rules.Tests.Flow;

public sealed class SingleUseLocalRuleTests
{
    [Theory]
    [InlineData("public class Person { public int Age() { var years = 36; return years; } }")]
    [InlineData("public class Person { public int Age() { int years = 36; return years + 1; } }")]
    [InlineData("public class Person { public int Age(bool known) { if (known) { var years = 36; return years; } return 0; } }")]
    [InlineData("public class Person { public int Age() { var years = 36; var months = 12; return years * months; } }")]
    [InlineData("public class Person { public async System.Threading.Tasks.Task<int> Age(System.Threading.Tasks.Task<int> years) { var counted = await years; return counted + 1; } }")]
    [InlineData("public class Person { public int Age(int[] years) { var all = years; foreach (var year in all) return year; return 0; } }")]
    public void Rule_ReportsALocalThatCouldBeWrittenWhereItIsRead(string snippet) =>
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
    [InlineData("public class Person { public System.Func<int> Age() { var years = 36; return () => years; } }")]
    [InlineData("public class Person { public int Age(bool known) { var years = 36; if (known) { System.Console.WriteLine(); return years; } return 0; } }")]
    [InlineData("public class Person { public int Age() { var years = 36; try { return years; } finally { } } }")]
    [InlineData("public class Person { public int Age(int[] all) { var years = 36; foreach (var year in all) return years; return 0; } }")]
    [InlineData("public class Person { public int Age() { var years = 36; System.Console.WriteLine(); return years; } }")]
    [InlineData("public class Person { public int Age(ref int years) { var given = 36; Set(ref given); return 0; } private static void Set(ref int years) { } }")]
    [InlineData("public class Person { public async System.Threading.Tasks.Task<int> Age(System.Threading.Tasks.Task<int> years) { var counted = await years; return counted + await years; } }")]
    [InlineData("public class Person { public async System.Threading.Tasks.Task<int> Age(System.Threading.Tasks.Task<int> years) { var counted = await years; var months = await years; return counted * months + months; } }")]
    [InlineData("public class Person { public int Age(object gate) { var years = 36; lock (gate) return years; } }")]
    [InlineData("public class Person { public object Age() { object years = 36; return Shown(years); } private static object Shown<T>(T value) => value; }")]
    [InlineData("public class Person { public System.Func<int> Age() { System.Func<int> years = () => 36; return years; } }")]
    public void Rule_PassesALocalThatCannotBeWrittenWhereItIsRead(string snippet) =>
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
