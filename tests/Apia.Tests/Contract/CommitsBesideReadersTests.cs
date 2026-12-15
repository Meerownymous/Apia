using Apia.Query;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Contract;

/// <summary>Commits go out beside readers that never pause.</summary>
public sealed class CommitsBesideReadersTests
{
    private const int READERS = 8;
    private const int FEWEST_COMMITS = 10;
    private const double SECONDS = 1.5;

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_GoesOutManyTimes_WhileReadersReadWithoutAPause(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "read all the time", 0, DateTime.UnixEpoch);
        var seedingBranch = memory.NewBranch();
        await seedingBranch.Save(post);
        await seedingBranch.Commit();
        using var readingTime = new CancellationTokenSource(
            TimeSpan.FromSeconds(SECONDS)
        );
        var readers = Enumerable.Range(0, READERS)
            .Select(_ => Task.Run(async () =>
            {
                while (!readingTime.IsCancellationRequested)
                    await memory.Entities<Post>()
                        .Entity(post.PostId);
            })).ToArray();
        var commits = 0;
        while (!readingTime.IsCancellationRequested)
        {
            var branch = memory.NewBranch();
            await branch.Save(
                new Post(Guid.NewGuid(), post.AuthorId, "written beside the readers", 0, DateTime.UnixEpoch)
            );
            await branch.Commit();
            commits++;
        }
        await Task.WhenAll(readers);
        Assert.True(commits >= FEWEST_COMMITS, $"{commits} commits went out in {SECONDS} seconds beside {READERS} readers.");
    }
}
