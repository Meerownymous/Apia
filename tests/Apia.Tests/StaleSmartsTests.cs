using Apia.Memory;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Ram;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Query;
using Apia.Tests.Scoping;
using Xunit;

namespace Apia.Tests;

public sealed class StaleSmartsTests
{
    [Fact]
    public async Task AnswerChanged_IsTrue_ForTheAggregateAnsweredDifferently() =>
        Assert.True(
            (await StaleOutcome())
                .AnswerChanged(new AllPostsQuery())
        );

    [Fact]
    public async Task AnswerChanged_IsFalse_ForTheAggregateAnsweredTheSame() =>
        Assert.False(
            (await StaleOutcome())
                .AnswerChanged(new AllEntitiesQuery<User>())
        );

    [Fact]
    public void AnswerChanged_IsTrue_ForTheProjectionAnsweredDifferently()
    {
        var query = new PostCountQuery(Guid.NewGuid());

        Assert.True(
            new Stale(
                [],
                [
                    new ChangedAnswer($"{query}")
                ]
            )
                .AnswerChanged(query)
        );
    }

    /// <summary>What came of a commit, within a scope, that rests on all users and on all posts, one of which arrived meanwhile.</summary>
    private static async Task<Stale> StaleOutcome()
    {
        IMemory memory = new RamMemory(new ExampleBlueprint());
        var branch =
            new ScopedMemory(
                memory,
                new EmptyWarps(),
                new EmptyScopes()
                    .With(
                        new UsernameScope("Ada")
                    )
            )
                .Branches()
                .Branch();
        await branch.Aggregate(new AllPostsQuery())
            .ToListAsync();
        await branch.Aggregate(new AllEntitiesQuery<User>())
            .ToListAsync();
        var meddlingBranch = memory.Branches()
            .Branch();
        await meddlingBranch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "post", 0, DateTime.UnixEpoch)
        );
        await meddlingBranch.Commit();
        await branch.Save(
            new User(Guid.NewGuid(), "Ada")
        );
        return await branch.Commit()
            .Match(_ => throw new InvalidOperationException("Committed"), stale => stale);
    }
}
