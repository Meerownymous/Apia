using Apia.Memory.Branch.Revisions;
using Apia.Query;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Contract;

/// <summary>Tests that the branches of one memory renew each revision once before they start again.</summary>
public sealed class RevisionTurnTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_RenewsEveryRevisionOnce_WhenAsManyBranchesCommitOneAfterAnother(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var revisionIds = new RevisionIds();
        foreach (var index in Enumerable.Range(0, revisionIds.Count))
        {
            var branch = memory.NewBranch();
            await branch.Save(
                new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch)
            );
            await branch.Commit();
        }

        Assert.Equal(
            revisionIds.Count,
            await memory.Recall()
                .Entities<Revision<Post>>()
                .All()
                .CountAsync()
        );
    }
}
