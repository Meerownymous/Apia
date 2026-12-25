using Apia.Memory;
using Apia.File;
using Apia.Identity;
using Apia.Memory.Store;
using Apia.Query;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Storing;
using Xunit;

namespace Apia.Tests.File;

/// <summary>Tests of an added store in File that is read while the memory publishes a commit.</summary>
public sealed class PublicationFinishingStoreTests
{
    [Fact]
    public async Task Entities_Entity_ReturnsTheEntity_WhenACommitRecordsItsPublicationDuringTheRead()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        // The gate opens once a commit has recorded its moves. The commit then waits for this read to end its turn, and
        // the added store is read inside that turn.
        var recording = Task.Run(async () =>
        {
            while (!System.IO.File.Exists(
                Path.Combine(directory, ".apia.publication")
            ))
                await Task.Delay(1);
        });
        var memory = new DeterminismVerifyingMemory(
            new FileMemory(
                directory,
                new EmptyWarps(),
                new EmptyChangeStagingStores<IFileChangeSet>()
                    .With(changeSet =>
                        new GatedStore<Post>(
                            recording,
                            new FileStore<Post>(
                                new IdVerifyingIdentity<Post>(new ExampleIdentities()),
                                changeSet,
                                new SharedDirectoryGuard(
                                    Path.Combine(directory, "posts"),
                                    ".posts.readers"
                                ),
                                new IndexedEntityFiles<Post>(
                                    Path.Combine(directory, "posts"),
                                    new SystemTextEntityJson<Post>()
                                )
                            )
                        )
                    ),
                new ExampleBlueprint()
            )
        );
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "read beside a publication", 0, DateTime.UnixEpoch);
        var seedingBranch = memory.NewBranch();
        await seedingBranch.Save(post);
        await seedingBranch.Commit();
        var reading = memory.Entities<Post>()
            .Entity(post.PostId);
        // These are more users than the log may have, so the commit merges them into the index and records its moves.
        var mergingBranch = memory.NewBranch();
        foreach (var number in Enumerable.Range(0, 1100))
            await mergingBranch.Save(
                new User(Guid.NewGuid(), $"user {number}")
            );
        var commit = mergingBranch.Commit();

        Assert.Equal(
            post,
            await reading.WaitAsync(
                TimeSpan.FromSeconds(90)
            ).Match(found => found, _ => throw new InvalidOperationException("NotFound"))
        );
        await commit;
    }

    [Fact]
    public async Task Branch_Commit_GoesOut_WhileAFullReadOfAnAddedStoreStreams()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        var begun = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var commitSignal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var memory = new DeterminismVerifyingMemory(
            new FileMemory(
                directory,
                new EmptyWarps(),
                new EmptyChangeStagingStores<IFileChangeSet>()
                    .With(changeSet =>
                        new GatedStreamStore<Post>(
                            begun,
                            commitSignal.Task,
                            new FileStore<Post>(
                                new IdVerifyingIdentity<Post>(new ExampleIdentities()),
                                changeSet,
                                new SharedDirectoryGuard(
                                    Path.Combine(directory, "posts"),
                                    ".posts.readers"
                                ),
                                new IndexedEntityFiles<Post>(
                                    Path.Combine(directory, "posts"),
                                    new SystemTextEntityJson<Post>()
                                )
                            )
                        )
                    ),
                new ExampleBlueprint()
            )
        );
        var seedingBranch = memory.NewBranch();
        foreach (var number in Enumerable.Range(0, 2))
            await seedingBranch.Save(
                new Post(Guid.NewGuid(), Guid.NewGuid(), $"seeded {number}", 0, DateTime.UnixEpoch)
            );
        await seedingBranch.Commit();
        // The read stops at its first post and continues only after the commit is published.
        var reading = memory.Entities<Post>()
            .All()
            .ToListAsync()
            .AsTask();
        await begun.Task.WaitAsync(
            TimeSpan.FromSeconds(30)
        );
        // These are more users than the log may have, so the commit merges them into the index and moves files while
        // readers wait.
        var mergingBranch = memory.NewBranch();
        foreach (var number in Enumerable.Range(0, 1100))
            await mergingBranch.Save(
                new User(Guid.NewGuid(), $"user {number}")
            );
        var commit = mergingBranch.Commit();
        var finished = await Task.WhenAny(
            commit,
            Task.Delay(
                TimeSpan.FromSeconds(10)
            )
        );
        commitSignal.TrySetResult();
        await reading;

        Assert.Same(commit, finished);
    }
}
