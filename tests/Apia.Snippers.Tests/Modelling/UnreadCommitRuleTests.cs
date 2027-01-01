using Apia.Modelling;
using Snippers.Boilerplate.Testing;
using Xunit;

namespace Apia.Snippers.Tests.Modelling;

public sealed class UnreadCommitRuleTests
{
    [Theory]
    [InlineData("await Commit();")]
    [InlineData("await Commit().ConfigureAwait(false);")]
    [InlineData("await Save().Then(Commit);")]
    [InlineData("Func<Task> work = async () => await Commit(); await work();")]
    public void Rule_ReportsACommitThatNothingReads(string statements) =>
        Assert.Equal(
            ["APIA7002_UnreadCommit"],
            new ReportedIds(
                new UnreadCommitRule(),
                new CommitSnippet(statements)
                    .Code()
            )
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
            new ReportedIds(
                new UnreadCommitRule(),
                new CommitSnippet(statements)
                    .Code()
            )
        );
}
