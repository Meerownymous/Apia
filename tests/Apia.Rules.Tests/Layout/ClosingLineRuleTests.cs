using Apia.Rules.Layout;
using Xunit;

namespace Apia.Rules.Tests.Layout;

public sealed class ClosingLineRuleTests
{
    [Fact]
    public void Rule_ReportsACallBelowAClosingParenthesis() =>
        Assert.Contains(
            "APIA2006",
            new ReportedIds(
                new ClosingLineRule(),
                """
                using System.Linq;

                public class Sum
                {
                    public int Value(int[] numbers)
                    {
                        return numbers.Where(
                            n => n > 0
                        )
                            .Count();
                    }
                }
                """
            )
        );

    [Fact]
    public void Rule_ReportsACallBelowSeveralClosingSigns() =>
        Assert.Contains(
            "APIA2006",
            new ReportedIds(
                new ClosingLineRule(),
                """
                using System.Linq;

                public class Sum
                {
                    public int Value(int[] numbers)
                    {
                        return numbers.Concat(
                            new[]
                            {
                                1
                            })
                            .Count();
                    }
                }
                """
            )
        );

    [Fact]
    public void Rule_ReportsAMemberBelowAClosingBrace() =>
        Assert.Contains(
            "APIA2006",
            new ReportedIds(
                new ClosingLineRule(),
                """
                using System.Linq;

                public class Sum
                {
                    public int Value(int[] numbers)
                    {
                        return new System.Text.StringBuilder
                        {
                            Capacity = 1
                        }
                            .Length;
                    }
                }
                """
            )
        );

    [Fact]
    public void Rule_PassesACallBehindAClosingParenthesis() =>
        Assert.Empty(
            new ReportedIds(
                new ClosingLineRule(),
                """
                using System.Linq;

                public class Sum
                {
                    public int Value(int[] numbers)
                    {
                        return numbers.Where(
                            n => n > 0
                        ).Count();
                    }
                }
                """
            )
        );

    [Fact]
    public void Rule_PassesACallBelowALineThatHoldsMore() =>
        Assert.Empty(
            new ReportedIds(
                new ClosingLineRule(),
                """
                using System.Linq;

                public class Sum
                {
                    public int Value(int[] numbers)
                    {
                        return numbers.Where(n => n > 0)
                            .Count();
                    }
                }
                """
            )
        );

    [Fact]
    public void Rule_PassesACallBelowAClosingLineAndAComment() =>
        Assert.Empty(
            new ReportedIds(
                new ClosingLineRule(),
                """
                using System.Linq;

                public class Sum
                {
                    public int Value(int[] numbers)
                    {
                        return numbers.Where(
                            n => n > 0
                        )
                            // the positive ones are counted
                            .Count();
                    }
                }
                """
            )
        );
}
