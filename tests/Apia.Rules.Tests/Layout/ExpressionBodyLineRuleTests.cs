using Apia.Rules.Layout;
using Xunit;

namespace Apia.Rules.Tests.Layout;

public sealed class ExpressionBodyLineRuleTests
{
    [Fact]
    public void Rule_ReportsAnArrowBeginningALine() =>
        Assert.Contains(
            "APIA2004",
            new ReportedIds(
                new ExpressionBodyLineRule(),
                """
                using System.Linq;
                using System.Threading.Tasks;

                public class Sum
                {
                    public int Value()
                        => 1;
                }
                """
            )
        );

    [Fact]
    public void Rule_ReportsAnAwaitBelowItsArrow() =>
        Assert.Contains(
            "APIA2004",
            new ReportedIds(
                new ExpressionBodyLineRule(),
                """
                using System.Linq;
                using System.Threading.Tasks;

                public class Sum
                {
                    public async Task<int> Value() =>
                        await Task.FromResult(1);
                }
                """
            )
        );

    [Fact]
    public void Rule_ReportsABrokenChainBeginningBehindTheArrow() =>
        Assert.Contains(
            "APIA2004",
            new ReportedIds(
                new ExpressionBodyLineRule(),
                """
                using System.Linq;
                using System.Threading.Tasks;

                public class Sum
                {
                    public int Value(int[] numbers) => numbers.Distinct()
                        .Count();
                }
                """
            )
        );

    [Fact]
    public void Rule_ReportsABrokenConditionalBeginningBehindTheArrow() =>
        Assert.Contains(
            "APIA2004",
            new ReportedIds(
                new ExpressionBodyLineRule(),
                """
                using System.Linq;
                using System.Threading.Tasks;

                public class Sum
                {
                    public int Value(bool empty) => empty
                        ? 0
                        : 1;
                }
                """
            )
        );

    [Fact]
    public void Rule_PassesAnExpressionBelowItsArrow() =>
        Assert.Empty(
            new ReportedIds(
                new ExpressionBodyLineRule(),
                """
                using System.Linq;
                using System.Threading.Tasks;

                public class Sum
                {
                    public int Value(int[] numbers) =>
                        numbers.Distinct()
                            .Count();
                }
                """
            )
        );

    [Fact]
    public void Rule_PassesAnAwaitBesideItsArrow() =>
        Assert.Empty(
            new ReportedIds(
                new ExpressionBodyLineRule(),
                """
                using System.Linq;
                using System.Threading.Tasks;

                public class Sum
                {
                    public async Task<int> Value() => await
                        Task.FromResult(1);
                }
                """
            )
        );

    [Fact]
    public void Rule_PassesACallWhoseArgumentsSpanLines() =>
        Assert.Empty(
            new ReportedIds(
                new ExpressionBodyLineRule(),
                """
                using System.Linq;
                using System.Threading.Tasks;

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
    public void Rule_PassesAMemberOnOneLine() =>
        Assert.Empty(
            new ReportedIds(
                new ExpressionBodyLineRule(),
                """
                using System.Linq;
                using System.Threading.Tasks;

                public class Sum
                {
                    public int Value() => 1;
                }
                """
            )
        );
}
