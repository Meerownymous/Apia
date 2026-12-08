using Apia.Rules.Layout;
using Xunit;

namespace Apia.Rules.Tests.Layout;

public sealed class ConditionalLineRuleTests
{
    [Fact]
    public void Rule_ReportsAQuestionMarkBehindTheCondition() =>
        Assert.Contains(
            "APIA2003",
            new ReportedIds(
                new ConditionalLineRule(),
                """
                using System.Linq;

                public class Sign
                {
                    public int Value(int[] numbers, bool empty)
                    {
                        return empty ? 0
                            : 1;
                    }
                }
                """
            )
        );

    [Fact]
    public void Rule_ReportsAColonBehindTheFirstArm() =>
        Assert.Contains(
            "APIA2003",
            new ReportedIds(
                new ConditionalLineRule(),
                """
                using System.Linq;

                public class Sign
                {
                    public int Value(int[] numbers, bool empty)
                    {
                        return empty
                            ? 0 : 1;
                    }
                }
                """
            )
        );

    [Fact]
    public void Rule_ReportsSignsLevelWithTheConditionsLine() =>
        Assert.Contains(
            "APIA2003",
            new ReportedIds(
                new ConditionalLineRule(),
                """
                using System.Linq;

                public class Sign
                {
                    public int Value(int[] numbers, bool empty)
                    {
                        return empty
                        ? 0
                        : 1;
                    }
                }
                """
            )
        );

    [Fact]
    public void Rule_PassesSignsOneLevelUnderTheCondition() =>
        Assert.Empty(
            new ReportedIds(
                new ConditionalLineRule(),
                """
                using System.Linq;

                public class Sign
                {
                    public int Value(int[] numbers, bool empty)
                    {
                        return empty
                            ? 0
                            : 1;
                    }
                }
                """
            )
        );

    [Fact]
    public void Rule_PassesSignsTwoLevelsUnderABrokenChain() =>
        Assert.Empty(
            new ReportedIds(
                new ConditionalLineRule(),
                """
                using System.Linq;

                public class Sign
                {
                    public int Value(int[] numbers, bool empty)
                    {
                        return numbers
                            .Distinct()
                            .Count() > 0
                                ? 1
                                : 0;
                    }
                }
                """
            )
        );

    [Fact]
    public void Rule_PassesAConditionalInsideTheArmOfAnother() =>
        Assert.Empty(
            new ReportedIds(
                new ConditionalLineRule(),
                """
                using System.Linq;

                public class Sign
                {
                    public int Value(int[] numbers, bool empty)
                    {
                        return empty
                            ? 0
                            : numbers.Length > 1
                                ? 2
                                : 1;
                    }
                }
                """
            )
        );

    [Fact]
    public void Rule_PassesAConditionalOnOneLine() =>
        Assert.Empty(
            new ReportedIds(
                new ConditionalLineRule(),
                """
                using System.Linq;

                public class Sign
                {
                    public int Value(int[] numbers, bool empty)
                    {
                        return empty ? 0 : 1;
                    }
                }
                """
            )
        );
}
