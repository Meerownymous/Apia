using Apia.Rules.Names;
using Xunit;

namespace Apia.Rules.Tests.Names;

public sealed class FunctionNameRuleTests
{
    [Theory]
    [InlineData("public class Plan(System.Func<int, string> plain) { }")]
    [InlineData("public class Plan { public void Draw(System.Func<int, string> drawn) { } }")]
    [InlineData("public class Plan { private readonly System.Func<int, string> drawn = number => \"\"; }")]
    public void Rule_ReportsAFunctionWhoseNameLeavesOutWhatItMakesOfWhat(string snippet) =>
        Assert.Contains(
            "APIA4005",
            new ReportedIds(new FunctionNameRule(), snippet)
        );

    [Theory]
    [InlineData("public class Plan(System.Func<int, string> numberAsText) { }")]
    [InlineData("public class Plan(System.Func<string> now) { }")]
    [InlineData("public class Plan(System.Func<int, bool> holds) { }")]
    [InlineData("public class Plan(System.Func<int, string, string> answer) { }")]
    [InlineData("public class Plan(System.Func<int, System.Threading.Tasks.Task> kept) { }")]
    [InlineData("public class Plan { public T Draw<T>(System.Func<int, T> first) => first(1); }")]
    public void Rule_PassesAFunctionNamedForBothAndOneThatMakesNothing(string snippet) =>
        Assert.Empty(
            new ReportedIds(new FunctionNameRule(), snippet)
        );
}
