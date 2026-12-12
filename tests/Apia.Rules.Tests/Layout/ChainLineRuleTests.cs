using Apia.Rules.Layout;
using Xunit;

namespace Apia.Rules.Tests.Layout;

public sealed class ChainLineRuleTests
{
    [Fact]
    public void Rule_ReportsACallBehindAnotherOneInABrokenChain() =>
        Assert.Contains(
            "APIA2002",
            new ReportedIds(
                new ChainLineRule(),
                """
                using System.Linq;

                public class Sum
                {
                    private int[] Numbers() => new[] { 1, 2 };

                    public int Value(int[] numbers)
                    {
                        return numbers.Where(n => n > 0).Distinct()
                            .Count();
                    }
                }
                """
            )
        );

    [Fact]
    public void Rule_ReportsACallBehindTheOneTheChainStartsWith() =>
        Assert.Contains(
            "APIA2002",
            new ReportedIds(
                new ChainLineRule(),
                """
                using System.Linq;

                public class Sum
                {
                    private int[] Numbers() => new[] { 1, 2 };

                    public int Value(int[] numbers)
                    {
                        return Numbers().Distinct()
                            .Count();
                    }
                }
                """
            )
        );

    [Fact]
    public void Rule_ReportsADotDeeperThanOneLevel() =>
        Assert.Contains(
            "APIA2002",
            new ReportedIds(
                new ChainLineRule(),
                """
                using System.Linq;

                public class Sum
                {
                    private int[] Numbers() => new[] { 1, 2 };

                    public int Value(int[] numbers)
                    {
                        return numbers.Distinct()
                                .Count();
                    }
                }
                """
            )
        );

    [Fact]
    public void Rule_PassesAFirstCallOnTheLineOfItsReceiver() =>
        Assert.Empty(
            new ReportedIds(
                new ChainLineRule(),
                """
                using System.Linq;

                public class Sum
                {
                    private int[] Numbers() => new[] { 1, 2 };

                    public int Value(int[] numbers)
                    {
                        return numbers.Distinct()
                            .Count();
                    }
                }
                """
            )
        );

    [Fact]
    public void Rule_PassesAFirstCallOnALineOfItsOwn() =>
        Assert.Empty(
            new ReportedIds(
                new ChainLineRule(),
                """
                using System.Linq;

                public class Sum
                {
                    private int[] Numbers() => new[] { 1, 2 };

                    public int Value(int[] numbers)
                    {
                        return numbers
                            .Distinct()
                            .Count();
                    }
                }
                """
            )
        );

    [Fact]
    public void Rule_PassesAChainOnOneLine() =>
        Assert.Empty(
            new ReportedIds(
                new ChainLineRule(),
                """
                using System.Linq;

                public class Sum
                {
                    private int[] Numbers() => new[] { 1, 2 };

                    public int Value(int[] numbers)
                    {
                        return numbers.Where(n => n > 0).Distinct().Count();
                    }
                }
                """
            )
        );

    [Fact]
    public void Rule_ReportsACallBesideTheConstructionABrokenChainStartsWith() =>
        Assert.Contains(
            "APIA2002",
            new ReportedIds(
                new ChainLineRule(),
                """
                using System.Linq;

                public class Sum
                {
                    public int Value(int[] numbers)
                    {
                        return new System.Collections.Generic.List<int>(numbers).Distinct()
                            .Count();
                    }
                }
                """
            )
        );

    [Fact]
    public void Rule_PassesAConstructionAloneOnTheFirstLine() =>
        Assert.Empty(
            new ReportedIds(
                new ChainLineRule(),
                """
                using System.Linq;

                public class Sum
                {
                    public int Value(int[] numbers)
                    {
                        return new System.Collections.Generic.List<int>(numbers)
                            .Distinct()
                            .Count();
                    }
                }
                """
            )
        );

    [Fact]
    public void Rule_PassesACallBehindAClosingLine() =>
        Assert.Empty(
            new ReportedIds(
                new ChainLineRule(),
                """
                using System.Linq;

                public class Sum
                {
                    public int Value(int[] numbers)
                    {
                        return numbers
                            .Where(
                                n => n > 0
                            ).Distinct()
                            .Count();
                    }
                }
                """
            )
        );
}
