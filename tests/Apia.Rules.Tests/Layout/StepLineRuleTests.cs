using Apia.Rules.Layout;
using Xunit;

namespace Apia.Rules.Tests.Layout;

public sealed class StepLineRuleTests
{
    [Fact]
    public void Rule_ReportsASecondCallOnTheLineOfTheFirst() =>
        Assert.Contains(
            "APIA2005",
            new ReportedIds(
                new StepLineRule(),
                """
                using System;
                using System.Linq;

                public class Sum
                {
                    public int Value(int[] numbers) =>
                        numbers.Distinct().Count();
                }
                """
            )
        );

    [Fact]
    public void Rule_ReportsACallBesideTheConstructionItFollows() =>
        Assert.Contains(
            "APIA2005",
            new ReportedIds(
                new StepLineRule(),
                """
                using System;
                using System.Linq;

                public class Sum
                {
                    public int Value(int[] numbers) =>
                        new System.Collections.Generic.List<int>(numbers).IndexOf(1);
                }
                """
            )
        );

    [Fact]
    public void Rule_ReportsACallHoldingACallOnOneLine() =>
        Assert.Contains(
            "APIA2005",
            new ReportedIds(
                new StepLineRule(),
                """
                using System;
                using System.Linq;

                public class Sum
                {
                    public int Value(int a, int b) =>
                        Math.Abs(Math.Max(a, b));
                }
                """
            )
        );

    [Fact]
    public void Rule_ReportsAnArgumentBesideOneThatHoldsAStep() =>
        Assert.Contains(
            "APIA2005",
            new ReportedIds(
                new StepLineRule(),
                """
                using System;
                using System.Linq;

                public class Sum
                {
                    public int Value(int a, int b) =>
                        Math.Max(a,
                            Math.Abs(b)
                        );
                }
                """
            )
        );

    [Fact]
    public void Rule_ReportsACrowdedBodyBesideItsArrow() =>
        Assert.Contains(
            "APIA2005",
            new ReportedIds(
                new StepLineRule(),
                """
                using System;
                using System.Linq;

                public class Sum
                {
                    public Func<int[], int> Value() =>
                        Sum => Math.Abs(Math.Max(1, 2));
                }
                """
            )
        );

    [Fact]
    public void Rule_PassesOneCallBehindItsReceiver() =>
        Assert.Empty(
            new ReportedIds(
                new StepLineRule(),
                """
                using System;
                using System.Linq;

                public class Sum
                {
                    public int Value(int[] numbers) => numbers.Count();
                }
                """
            )
        );

    [Fact]
    public void Rule_PassesACallHoldingCallsWithoutArguments() =>
        Assert.Empty(
            new ReportedIds(
                new StepLineRule(),
                """
                using System;
                using System.Linq;

                public class Sum
                {
                    public int Value(int[] numbers) => Math.Abs(numbers.Count());
                }
                """
            )
        );

    [Fact]
    public void Rule_PassesATargetTypedConstructionOfValuesAsAnArgument() =>
        Assert.Empty(
            new ReportedIds(
                new StepLineRule(),
                """
                using System;
                using System.Linq;

                public class Sum
                {
                    private int First(System.Collections.Generic.List<int> numbers) => numbers[0];

                    public int Value(int[] numbers) => First(new(numbers));
                }
                """
            )
        );

    [Fact]
    public void Rule_PassesALambdaHoldingOneCall() =>
        Assert.Empty(
            new ReportedIds(
                new StepLineRule(),
                """
                using System;
                using System.Linq;

                public class Sum
                {
                    public int Value(int[] numbers) => numbers.Count(number => Math.Abs(number) > 1);
                }
                """
            )
        );

    [Fact]
    public void Rule_PassesOneStepForEachLine() =>
        Assert.Empty(
            new ReportedIds(
                new StepLineRule(),
                """
                using System;
                using System.Linq;

                public class Sum
                {
                    public int Value(int[] numbers) =>
                        Math.Abs(
                            numbers.Where(number => number > 0)
                                .Count()
                        );
                }
                """
            )
        );

    [Fact]
    public void Rule_PassesALambdaOnTheLineOfTheCallItIsAloneIn() =>
        Assert.Empty(
            new ReportedIds(
                new StepLineRule(),
                """
                using System;
                using System.Linq;

                public class Sum
                {
                    public int Value(int[] numbers) =>
                        numbers.Sum(number =>
                            Math.Abs(
                                Math.Max(number, 0)
                            )
                        );
                }
                """
            )
        );

    [Fact]
    public void Rule_PassesCallsInsideAnInterpolation() =>
        Assert.Empty(
            new ReportedIds(
                new StepLineRule(),
                """
                using System;
                using System.Linq;

                public class Sum
                {
                    public string Value(int[] numbers) => $"{numbers.Distinct().Count()}";
                }
                """
            )
        );

    [Fact]
    public void Rule_ReportsACrowdedSourceBesideTheLoopItFeeds() =>
        Assert.Contains(
            "APIA2005",
            new ReportedIds(
                new StepLineRule(),
                """
                using System.Linq;

                public class Sum
                {
                    public void Value(int[] numbers)
                    {
                        foreach (var number in numbers.Distinct()
                            .Reverse()
                        )
                        {
                        }
                    }
                }
                """
            )
        );

    [Fact]
    public void Rule_PassesALaterCallBehindAClosingLine() =>
        Assert.Empty(
            new ReportedIds(
                new StepLineRule(),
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
}
