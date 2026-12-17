using Apia.Modelling;
using Xunit;

namespace Apia.Rules.Tests.Modelling;

public sealed class UnreadCommitRuleTests
{
    [Theory]
    [InlineData("await Commit();")]
    [InlineData("await Commit().ConfigureAwait(false);")]
    [InlineData("await Save().Then(Commit);")]
    [InlineData("Func<Task> work = async () => await Commit(); await work();")]
    public void Rule_ReportsACommitThatNothingReads(string statements) =>
        Assert.Equal(
            ["APIA7002"],
            IdsOfRunning(statements)
        );

    [Theory]
    [InlineData("var outcome = await Commit();")]
    [InlineData("_ = await Commit();")]
    [InlineData("if (await Commit() is { Value: Stale }) throw new Exception();")]
    [InlineData("(await Commit()).Switch(committed => { }, stale => { });")]
    [InlineData("await Run();")]
    [InlineData("await Run(() => Commit());")]
    [InlineData("await Task.CompletedTask;")]
    public void Rule_PassesACommitThatIsReadAndEveryOtherOutcome(string statements) =>
        Assert.Empty(
            IdsOfRunning(statements)
        );

    /// <summary>The ids reported for a method of the statements.</summary>
    private static ReportedIds IdsOfRunning(string statements) =>
        new(
            new UnreadCommitRule(),
            Snippet(statements)
        );

    /// <summary>A method of the statements, beside the outcomes they await.</summary>
    private static string Snippet(string statements) =>
        $$"""
        using System;
        using System.Threading.Tasks;
        using Apia.Memory.Branch.Commit;
        using OneOf;

        namespace OneOf
        {
            public sealed record OneOf<T0, T1>(object Value)
            {
                public void Switch(Action<T0> first, Action<T1> second) { }
            }
        }

        namespace Apia.Memory.Branch.Commit
        {
            public sealed record Committed;
            public sealed record Stale;
        }

        public sealed record Post;

        public static class Chaining
        {
            public static Task<T> Then<T>(this Task done, Func<Task<T>> next) => next();
        }

        public sealed class Snippet
        {
            public async Task Answer() { {{statements}} }
            private static Task<OneOf<Committed, Stale>> Commit() => throw new Exception();
            private static Task<OneOf<Post, Stale>> Run(Func<Task>? work = null) => throw new Exception();
            private static Task Save() => throw new Exception();
        }
        """;
}
