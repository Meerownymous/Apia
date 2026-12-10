using Apia.Rules.Types;
using Xunit;

namespace Apia.Rules.Tests.Types;

public sealed class StaticFieldRuleTests
{
    [Theory]
    [InlineData("private static int count;")]
    [InlineData("private static readonly int[] sizes = { 4 };")]
    [InlineData("private static int Count { get; set; }")]
    public void Rule_ReportsWhatEveryInstanceShares(string member) =>
        Assert.Contains(
            "APIA1012",
            new ReportedIds(new StaticFieldRule(), $$"""public class Log { {{member}} }""")
        );

    [Theory]
    [InlineData("public class Log { private const int MAX_BYTES = 4; }")]
    [InlineData("public class Log { private readonly int[] sizes = { 4 }; }")]
    [InlineData("public class Log { private static int Bytes() => 4; }")]
    [InlineData("public enum Size { Small, Large }")]
    public void Rule_PassesConstantsAndWhatOneInstanceHolds(string code) =>
        Assert.Empty(
            new ReportedIds(new StaticFieldRule(), code)
        );
}
