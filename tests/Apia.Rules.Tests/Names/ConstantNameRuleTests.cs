using Apia.Rules.Names;
using Xunit;

namespace Apia.Rules.Tests.Names;

public sealed class ConstantNameRuleTests
{
    [Theory]
    [InlineData("private const int MaxBytes = 4;")]
    [InlineData("private static readonly int[] Sizes = { 4 };")]
    public void Rule_ReportsAConstantInSmallLetters(string field) =>
        Assert.Contains(
            "APIA4002",
            new ReportedIds(new ConstantNameRule(), $$"""public class Log { {{field}} }""")
        );

    [Theory]
    [InlineData("private const int MAX_BYTES = 4;")]
    [InlineData("private static readonly int[] SIZES = { 4 };")]
    [InlineData("private readonly int bytes = 4;")]
    public void Rule_PassesAConstantInCapitalsAndAField(string field) =>
        Assert.Empty(
            new ReportedIds(new ConstantNameRule(), $$"""public class Log { {{field}} }""")
        );
}
