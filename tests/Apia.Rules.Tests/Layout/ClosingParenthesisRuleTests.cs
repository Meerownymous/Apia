using Apia.Rules.Layout;
using Xunit;

namespace Apia.Rules.Tests.Layout;

public sealed class ClosingParenthesisRuleTests
{
    [Fact]
    public void Rule_ReportsAParenthesisBehindTheLastArgument()
        => Assert.Contains(
            "APIA2001",
            new ReportedIds(
                new ClosingParenthesisRule(),
                """
                public class Sum
                {
                    public int Value() => System.Math.Max(
                        1,
                        2);
                }
                """
            )
        );

    [Fact]
    public void Rule_ReportsAParenthesisDeeperThanItsOpeningLine()
        => Assert.Contains(
            "APIA2001",
            new ReportedIds(
                new ClosingParenthesisRule(),
                """
                public class Sum
                {
                    public int Value() => System.Math.Max(
                        1,
                        2
                        );
                }
                """
            )
        );

    [Fact]
    public void Rule_ReportsAParenthesisBehindTheLastParameter()
        => Assert.Contains(
            "APIA2001",
            new ReportedIds(
                new ClosingParenthesisRule(),
                """
                public record Pair(
                    int Left,
                    int Right);
                """
            )
        );

    [Fact]
    public void Rule_PassesAParenthesisLevelWithItsOpeningLine()
        => Assert.Empty(
            new ReportedIds(
                new ClosingParenthesisRule(),
                """
                public class Sum
                {
                    public int Value() => System.Math.Max(
                        1,
                        2
                    );
                }
                """
            )
        );

    [Fact]
    public void Rule_PassesAParenthesisBehindTheBraceOfALambdaBlock()
        => Assert.Empty(
            new ReportedIds(
                new ClosingParenthesisRule(),
                """
                public class Work
                {
                    public System.Threading.Tasks.Task Done() => System.Threading.Tasks.Task.Run(() =>
                    {
                    });
                }
                """
            )
        );

    [Fact]
    public void Rule_PassesTwoParenthesesClosingPairsOfOneLine()
        => Assert.Empty(
            new ReportedIds(
                new ClosingParenthesisRule(),
                """
                public class Sum
                {
                    public int Value() => System.Math.Abs(System.Math.Max(
                        1,
                        2
                    ));
                }
                """
            )
        );

    [Fact]
    public void Rule_PassesAPairOnOneLine()
        => Assert.Empty(
            new ReportedIds(
                new ClosingParenthesisRule(),
                "public record Pair(int Left, int Right);"
            )
        );
}
