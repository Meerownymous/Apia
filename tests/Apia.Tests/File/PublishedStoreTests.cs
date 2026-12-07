using Apia.Composition;
using Apia.File;
using Apia.Identity;
using Apia.Memory.Store;
using Apia.Query;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Storing;
using Xunit;

namespace Apia.Tests.File;

/// <summary>A specialised store of the file backend, read while the memory's publication goes out.</summary>
public sealed class PublishedStoreTests
{
    [Fact]
    public async Task Vault_Entity_ReturnsTheEntity_WhenACommitRecordsItsPublicationDuringTheRead()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        // The gate opens once a commit has recorded the moves of its publication, which then waits for this
        // read to let the readers' turn go; the specialised store reads on inside that turn.
        var recorded = Task.Run(async () =>
        {
            while (!System.IO.File.Exists(
                Path.Combine(directory, ".apia.publication")
            ))
                await Task.Delay(1);
        });
        var memory = new FileMemory(
            directory,
            new ExampleIdentities(),
            new EmptyWarps(),
            new EmptyStores<IPublication>()
                .With(publication =>
                    new GatedStore<Post>(
                        recorded,
                        new FileStore<Post>(
                            new GivenIdentity<Post>(new ExampleIdentities()),
                            publication,
                            new SharedDirectoryGuard(
                                Path.Combine(directory, "posts"),
                                ".posts.readers"
                            ),
                            new IndexedEntityFile<Post>(
                                Path.Combine(directory, "posts"),
                                new EntityJson<Post>()
                            )
                        )
                    )
                )
        );
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "read beside a publication", 0, DateTime.UnixEpoch);
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(post);
        await seeding.Commit();
        var reading = memory.Recall()
            .Vault<Post>()
            .Entity(post.PostId);
        // More users than the log holds, so the commit merges them into the index and records its moves.
        var merging = memory.Branches()
            .Branch();
        foreach (var number in Enumerable.Range(0, 300))
            await merging.Save(
                new User(Guid.NewGuid(), $"user {number}")
            );
        var committing = merging.Commit();

        Assert.Equal(
            post,
            await reading.WaitAsync(
                TimeSpan.FromSeconds(90)
            )
                .Match(found => found, _ => throw new InvalidOperationException("NotFound"))
        );
        await committing;
    }

    [Fact]
    public async Task Branch_Commit_GoesOut_WhileAFullReadOfASpecialisedStoreStreams()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        var begun = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var committed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var memory = new FileMemory(
            directory,
            new ExampleIdentities(),
            new EmptyWarps(),
            new EmptyStores<IPublication>()
                .With(publication =>
                    new GatedStreamStore<Post>(
                        begun,
                        committed.Task,
                        new FileStore<Post>(
                            new GivenIdentity<Post>(new ExampleIdentities()),
                            publication,
                            new SharedDirectoryGuard(
                                Path.Combine(directory, "posts"),
                                ".posts.readers"
                            ),
                            new IndexedEntityFile<Post>(
                                Path.Combine(directory, "posts"),
                                new EntityJson<Post>()
                            )
                        )
                    )
                )
        );
        var seeding = memory.Branches()
            .Branch();
        foreach (var number in Enumerable.Range(0, 2))
            await seeding.Save(
                new Post(Guid.NewGuid(), Guid.NewGuid(), $"seeded {number}", 0, DateTime.UnixEpoch)
            );
        await seeding.Commit();
        // The read holds its first post and reads on only once the commit has gone out.
        var reading = memory.Recall()
            .Vault<Post>()
            .All()
            .ToListAsync()
            .AsTask();
        await begun.Task.WaitAsync(
            TimeSpan.FromSeconds(30)
        );
        // More users than the log holds, so the commit merges them into the index and moves its files while
        // readers wait.
        var merging = memory.Branches()
            .Branch();
        foreach (var number in Enumerable.Range(0, 300))
            await merging.Save(
                new User(Guid.NewGuid(), $"user {number}")
            );
        var committing = merging.Commit();
        var finished = await Task.WhenAny(
            committing,
            Task.Delay(
                TimeSpan.FromSeconds(10)
            )
        );
        committed.TrySetResult();
        await reading;

        Assert.Same(committing, finished);
    }
}
