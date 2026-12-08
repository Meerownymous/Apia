using Apia.Rules.Types;
using Xunit;

namespace Apia.Rules.Tests.Types;

public sealed class StaticClassRuleTests
{
    [Fact]
    public void Rule_ReportsAStaticClassWithoutExtensions() =>
        Assert.Contains(
            "APIA1001",
            new ReportedIds(
                new StaticClassRule(),
                "public static class Constants { public const int Answer = 42; }"
            )
        );

    [Fact]
    public void Rule_PassesAStaticClassHoldingExtensions() =>
        Assert.Empty(
            new ReportedIds(
                new StaticClassRule(),
                "public static class TextSmarts { public static string Shouted(this string text) => text.ToUpper(); }"
            )
        );
}
