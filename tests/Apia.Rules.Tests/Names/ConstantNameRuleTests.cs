using Apia.Rules.Names;
using Xunit;

namespace Apia.Rules.Tests.Names;

public sealed class ConstantNameRuleTests
{
    [Theory]
    [InlineData("private const int MaxBytes = 4;")]
    [InlineData("private static readonly int[] SIZES = { 4 };")]
    [InlineData("private readonly int BYTES = 4;")]
    [InlineData("private static int BYTES() => 4;")]
    public void Rule_ReportsAConstantInSmallLetters_AndAnotherMemberInCapitals(string member) =>
        Assert.Contains(
            "APIA4002",
            new ReportedIds(new ConstantNameRule(), $$"""public class Log { {{member}} }""")
        );

    [Theory]
    [InlineData("private const int MAX_BYTES = 4;")]
    [InlineData("private static readonly int[] sizes = { 4 };")]
    [InlineData("private readonly int bytes = 4;")]
    [InlineData("private static int Bytes() => 4;")]
    public void Rule_PassesAConstantInCapitals_AndAnotherMemberInSmallLetters(string member) =>
        Assert.Empty(
            new ReportedIds(new ConstantNameRule(), $$"""public class Log { {{member}} }""")
        );
}
