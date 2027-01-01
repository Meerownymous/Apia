using Apia.Memory;
using Apia.File;
using Apia.Identity;
using Apia.Memory.Store;
using Apia.Query;
using Apia.Test.Shared;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Storing;
using Xunit;

namespace Apia.Tests.File;

public sealed class PublicationFinishingStoreTests
{
    [Fact]
    public async Task Entities_Entity_ReturnsTheEntity_WhenACommitRecordsItsPublicationDuringTheRead()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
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
                new AsChangeStagingStores<IFileChangeSet, Post>(changeSet =>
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
        var plantingBranch = memory.NewBranch();
        await plantingBranch.Save(post);
        await AssertBranch.Commits(() => plantingBranch.Commit());
        var reading = memory.Entities<Post>()
            .Entity(post.PostId);
        var mergingBranch = memory.NewBranch();
        foreach (var number in Enumerable.Range(0, 1100))
            await mergingBranch.Save(new User(Guid.NewGuid(), $"user {number}"));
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
                new AsChangeStagingStores<IFileChangeSet, Post>(changeSet =>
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
        var plantingBranch = memory.NewBranch();
        foreach (var number in Enumerable.Range(0, 2))
            await plantingBranch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), $"stored {number}", 0, DateTime.UnixEpoch));
        await AssertBranch.Commits(() => plantingBranch.Commit());
        var reading = memory.Entities<Post>()
            .All()
            .ToListAsync()
            .AsTask();
        await begun.Task.WaitAsync(
            TimeSpan.FromSeconds(30)
        );
        var mergingBranch = memory.NewBranch();
        foreach (var number in Enumerable.Range(0, 1100))
            await mergingBranch.Save(new User(Guid.NewGuid(), $"user {number}"));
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
