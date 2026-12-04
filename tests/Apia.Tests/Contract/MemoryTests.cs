using Apia.Composition;
using Apia.Memory.Branch.Commit;
using Apia.Query;
using Apia.Scope;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Apia.Tests.Query;
using Apia.Tests.Scoping;
using Xunit;

namespace Apia.Tests.Contract;

/// <summary>
/// The promises a use case relies on, exercised through the memory on every backend. A backend that
/// cannot run here is named as skipped, so a run says which backends it covered.
/// </summary>
public sealed class MemoryTests
{
    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Vault_Entity_ReturnsTheEntity_WhenSavedAndCommitted(IBackend backend)
    {
        var memory = backend.Memory();
        var user = new User(Guid.NewGuid(), "Miro");
        var branch = memory.Branches().Branch();
        await branch.Save(user);
        await branch.Commit();

        Assert.Equal(
            user,
            (await memory.Recall().Vault<User>().Entity(user.UserId))
                .Match(found => found, _ => throw new InvalidOperationException("NotFound")));
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Vault_Entity_ReturnsNotFound_WhenSavedAndNotCommitted(IBackend backend)
    {
        var memory = backend.Memory();
        var user = new User(Guid.NewGuid(), "Miro");
        await memory.Branches().Branch().Save(user);

        Assert.True((await memory.Recall().Vault<User>().Entity(user.UserId)).Match(_ => false, _ => true));
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Vault_Entity_ReturnsNotFound_WhenDeleted(IBackend backend)
    {
        var memory = backend.Memory();
        var user = new User(Guid.NewGuid(), "Miro");
        var saving = memory.Branches().Branch();
        await saving.Save(user);
        await saving.Commit();
        var deleting = memory.Branches().Branch();
        await deleting.Delete<User>(user.UserId);
        await deleting.Commit();

        Assert.True((await memory.Recall().Vault<User>().Entity(user.UserId)).Match(_ => false, _ => true));
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Vault_Entity_ReturnsTheLaterEntity_WhenSavedTwice(IBackend backend)
    {
        var memory = backend.Memory();
        var user = new User(Guid.NewGuid(), "Miro");
        var first = memory.Branches().Branch();
        await first.Save(user);
        await first.Commit();
        var second = memory.Branches().Branch();
        await second.Save(user with { Username = "Ralph" });
        await second.Commit();

        Assert.Equal(
            "Ralph",
            (await memory.Recall().Vault<User>().Entity(user.UserId))
                .Match(found => found.Username, _ => throw new InvalidOperationException("NotFound")));
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Vault_All_StreamsEveryEntity(IBackend backend)
    {
        var memory = backend.Memory();
        var branch = memory.Branches().Branch();
        await branch.Save(new User(Guid.NewGuid(), "Miro"));
        await branch.Save(new User(Guid.NewGuid(), "Ralph"));
        await branch.Commit();

        Assert.Equal(2, (await memory.Recall().Vault<User>().All().ToListAsync()).Count);
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Vault_Matching_StreamsOnlyEntitiesSatisfyingTheCondition(IBackend backend)
    {
        var memory = backend.Memory();
        var branch = memory.Branches().Branch();
        await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "liked", 7, DateTime.UtcNow));
        await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "unliked", 0, DateTime.UtcNow));
        await branch.Commit();

        Assert.Equal(
            "liked",
            (await memory.Recall().Vault<Post>().Matching(post => post.LikeCount > 3).ToListAsync()).Single().Content);
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Aggregate_Results_AreTheSameOnEveryBackend(IBackend backend)
    {
        var memory = backend.Memory();
        var author = new User(Guid.NewGuid(), "Miro");
        var post = new Post(Guid.NewGuid(), author.UserId, "Great unit test discovered", 1, DateTime.UtcNow);
        var branch = memory.Branches().Branch();
        await branch.Save(author);
        await branch.Save(post);
        await branch.Save(new Comment(Guid.NewGuid(), post.PostId, Guid.NewGuid(), "Mine smells like cat food", DateTime.UtcNow));
        await branch.Commit();

        Assert.Equal(
            new UserPostSummary(post.PostId, "Miro", post.Content, 1, 1, post.CreatedAt),
            (await memory.Recall().Aggregate(new UserFeed(author.UserId, 20)).ToListAsync()).Single());
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Aggregate_Results_AreEmpty_WhenTheAuthorWroteNothing(IBackend backend)
    {
        var memory = backend.Memory();
        var author = new User(Guid.NewGuid(), "Miro");
        var branch = memory.Branches().Branch();
        await branch.Save(author);
        await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow));
        await branch.Commit();

        Assert.Empty(await memory.Recall().Aggregate(new UserFeed(author.UserId, 20)).ToListAsync());
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Aggregate_Results_AreEmpty_WhenTheAuthorIsNotStored(IBackend backend)
    {
        var memory = backend.Memory();
        var unstoredAuthor = Guid.NewGuid();
        var branch = memory.Branches().Branch();
        await branch.Save(new Post(Guid.NewGuid(), unstoredAuthor, "written by nobody the memory holds", 0, DateTime.UtcNow));
        await branch.Commit();

        Assert.Empty(await memory.Recall().Aggregate(new UserFeed(unstoredAuthor, 20)).ToListAsync());
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Projection_Result_IsTheSameOnEveryBackend(IBackend backend)
    {
        var memory = backend.Memory();
        var author = Guid.NewGuid();
        var branch = memory.Branches().Branch();
        await branch.Save(new Post(Guid.NewGuid(), author, "one", 0, DateTime.UtcNow));
        await branch.Save(new Post(Guid.NewGuid(), author, "two", 0, DateTime.UtcNow));
        await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow));
        await branch.Commit();

        Assert.Equal(2, await memory.Recall().Projection(new PostCount(author)));
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Aggregate_Results_ComeFromTheOverride_WhenOneWasGiven(IBackend backend)
    {
        var author = new User(Guid.NewGuid(), "Miro");
        var memory = backend.Memory(new EmptyOverrides().With(new HandWrittenUserFeed()));
        var branch = memory.Branches().Branch();
        await branch.Save(author);
        await branch.Save(new Post(Guid.NewGuid(), author.UserId, "from the store", 0, DateTime.UtcNow));
        await branch.Commit();

        Assert.Equal(3, (await memory.Recall().Aggregate(new UserFeed(author.UserId, 3)).ToListAsync()).Count);
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Projection_Result_ComesFromTheOverride_WhenOneWasGiven(IBackend backend)
    {
        var author = Guid.NewGuid();
        var memory = backend.Memory(new EmptyOverrides().With(new HandWrittenPostCount(41)));
        var branch = memory.Branches().Branch();
        await branch.Save(new Post(Guid.NewGuid(), author, "from the store", 0, DateTime.UtcNow));
        await branch.Commit();

        Assert.Equal(41, await memory.Recall().Projection(new PostCount(author)));
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Aggregate_Results_AreTheSame_WithAndWithoutAnOverride(IBackend backend)
    {
        var author = new User(Guid.NewGuid(), "Miro");
        var latest = new Post(Guid.NewGuid(), author.UserId, "Great unit test discovered", 1, DateTime.UtcNow);
        var earlier = new Post(Guid.NewGuid(), author.UserId, "written first", 0, DateTime.UtcNow.AddMinutes(-1));
        var plain = backend.Memory();
        var overridden = backend.Memory(new EmptyOverrides().With(new ConditionedUserFeed()));
        foreach (var memory in new[] { plain, overridden })
        {
            var branch = memory.Branches().Branch();
            await branch.Save(author);
            await branch.Save(latest);
            await branch.Save(earlier);
            await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow));
            await branch.Save(new Comment(Guid.NewGuid(), latest.PostId, Guid.NewGuid(), "Mine smells like cat food", DateTime.UtcNow));
            await branch.Commit();
        }

        Assert.Equal(
            (await plain.Recall().Aggregate(new UserFeed(author.UserId, 1)).ToListAsync()).Single(),
            (await overridden.Recall().Aggregate(new UserFeed(author.UserId, 1)).ToListAsync()).Single());
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Projection_Result_IsTheSame_WithAndWithoutAnOverride(IBackend backend)
    {
        var author = Guid.NewGuid();
        var plain = backend.Memory();
        var overridden = backend.Memory(new EmptyOverrides().With(new ConditionedPostCount()));
        foreach (var memory in new[] { plain, overridden })
        {
            var branch = memory.Branches().Branch();
            await branch.Save(new Post(Guid.NewGuid(), author, "one", 0, DateTime.UtcNow));
            await branch.Save(new Post(Guid.NewGuid(), author, "two", 0, DateTime.UtcNow));
            await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow));
            await branch.Commit();
        }

        Assert.Equal(
            await plain.Recall().Projection(new PostCount(author)),
            await overridden.Recall().Projection(new PostCount(author)));
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Projection_Result_ComesFromTheQuery_WhenTheOverrideGivenIsForAnotherQuery(IBackend backend)
    {
        var author = Guid.NewGuid();
        var memory = backend.Memory(new EmptyOverrides().With(new ConditionedUserFeed()));
        var branch = memory.Branches().Branch();
        await branch.Save(new Post(Guid.NewGuid(), author, "one", 0, DateTime.UtcNow));
        await branch.Save(new Post(Guid.NewGuid(), author, "two", 0, DateTime.UtcNow));
        await branch.Commit();

        Assert.Equal(2, await memory.Recall().Projection(new PostCount(author)));
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Branch_Recall_ReadsItsOwnStagedSave(IBackend backend)
    {
        var memory = backend.Memory();
        var user = new User(Guid.NewGuid(), "Miro");
        var branch = memory.Branches().Branch();
        await branch.Save(user);

        Assert.Equal(
            user,
            (await branch.Recall().Vault<User>().Entity(user.UserId))
                .Match(found => found, _ => throw new InvalidOperationException("NotFound")));
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Branch_Recall_ReadsItsOwnStagedDelete(IBackend backend)
    {
        var memory = backend.Memory();
        var user = new User(Guid.NewGuid(), "Miro");
        var saving = memory.Branches().Branch();
        await saving.Save(user);
        await saving.Commit();
        var deleting = memory.Branches().Branch();
        await deleting.Delete<User>(user.UserId);

        Assert.True((await deleting.Recall().Vault<User>().Entity(user.UserId)).Match(_ => false, _ => true));
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Branch_Recall_ReadsItsOwnStagedSave_ThroughAQuery(IBackend backend)
    {
        var memory = backend.Memory();
        var branch = memory.Branches().Branch();
        await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "staged", 0, DateTime.UtcNow));

        Assert.Single(await branch.Recall().Aggregate(new AllPosts()).ToListAsync());
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Branch_Recall_CountsItsOwnStagedSaves_ThroughAQuery(IBackend backend)
    {
        var author = Guid.NewGuid();
        var branch = backend.Memory().Branches().Branch();
        await branch.Save(new Post(Guid.NewGuid(), author, "staged", 0, DateTime.UtcNow));
        await branch.Save(new Post(Guid.NewGuid(), author, "also staged", 0, DateTime.UtcNow));
        await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow));

        Assert.Equal(2, await branch.Recall().Projection(new PostCount(author)));
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Vault_Entity_ReturnsNotFound_WhenTheCommitFailed(IBackend backend)
    {
        var memory = backend.Memory();
        var measurement = new Measurement(Guid.NewGuid(), 21.5);
        var branch = memory.Branches().Branch();
        await branch.Save(measurement);
        await branch.Save(new Note(Guid.NewGuid(), "an entity no identity was given for"));
        try { await branch.Commit(); } catch (InvalidOperationException) { }

        Assert.True(
            (await memory.Recall().Vault<Measurement>().Entity(measurement.MeasurementId))
            .Match(_ => false, _ => true));
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Commit_ReportsCommitted_WhenNothingItReadChanged(IBackend backend)
    {
        var memory = backend.Memory();
        var user = new User(Guid.NewGuid(), "Miro");
        var seeding = memory.Branches().Branch();
        await seeding.Save(user);
        await seeding.Commit();
        var reading = memory.Branches().Branch();
        await reading.Recall().Vault<User>().Entity(user.UserId);
        await reading.Save(user with { Username = "Bart" });

        Assert.True((await reading.Commit()).Match(_ => true, _ => false));
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Commit_ReportsStaleNamingTheEntity_WhenAnEntityItReadChangedSince(IBackend backend)
    {
        var memory = backend.Memory();
        var user = new User(Guid.NewGuid(), "Miro");
        var seeding = memory.Branches().Branch();
        await seeding.Save(user);
        await seeding.Commit();
        var reading = memory.Branches().Branch();
        await reading.Recall().Vault<User>().Entity(user.UserId);
        var meddling = memory.Branches().Branch();
        await meddling.Save(user with { Username = "Ralph" });
        await meddling.Commit();
        await reading.Save(user with { Username = "Bart" });

        Assert.Equal(
            new[] { new Changed(typeof(User), user.UserId) },
            (await reading.Commit()).Match(
                _ => throw new InvalidOperationException("Committed"),
                stale => stale.Changes));
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Commit_ReportsStaleNamingEveryEntity_WhenEntitiesOfTwoTypesChangedSince(IBackend backend)
    {
        var memory = backend.Memory();
        var user = new User(Guid.NewGuid(), "Miro");
        var post = new Post(Guid.NewGuid(), user.UserId, "a thought", 0, DateTime.UtcNow);
        var seeding = memory.Branches().Branch();
        await seeding.Save(user);
        await seeding.Save(post);
        await seeding.Commit();
        var reading = memory.Branches().Branch();
        await reading.Recall().Vault<User>().Entity(user.UserId);
        await reading.Recall().Vault<Post>().Entity(post.PostId);
        var meddling = memory.Branches().Branch();
        await meddling.Save(user with { Username = "Ralph" });
        await meddling.Save(post with { LikeCount = 1 });
        await meddling.Commit();

        Assert.Equal(
            new HashSet<Changed>
            {
                new(typeof(User), user.UserId),
                new(typeof(Post), post.PostId)
            },
            (await reading.Commit()).Match(
                _ => throw new InvalidOperationException("Committed"),
                stale => stale.Changes.ToHashSet()));
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Commit_ReportsCommitted_WhenOnlyAStreamedEntityChangedSince(IBackend backend)
    {
        var memory = backend.Memory();
        var user = new User(Guid.NewGuid(), "Miro");
        var seeding = memory.Branches().Branch();
        await seeding.Save(user);
        await seeding.Commit();
        var streaming = memory.Branches().Branch();
        await streaming.Recall().Vault<User>().All().ToListAsync();
        var meddling = memory.Branches().Branch();
        await meddling.Save(user with { Username = "Ralph" });
        await meddling.Commit();
        await streaming.Save(new Post(Guid.NewGuid(), user.UserId, "a thought", 0, DateTime.UtcNow));

        Assert.True((await streaming.Commit()).Match(_ => true, _ => false));
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Commit_ReportsStaleNamingTheEntity_WhenAnIdItReadAsAbsentExistsSince(IBackend backend)
    {
        var memory = backend.Memory();
        var user = new User(Guid.NewGuid(), "Miro");
        var reading = memory.Branches().Branch();
        await reading.Recall().Vault<User>().Entity(user.UserId);
        var meddling = memory.Branches().Branch();
        await meddling.Save(user);
        await meddling.Commit();
        await reading.Save(user with { Username = "Bart" });

        Assert.Equal(
            new[] { new Changed(typeof(User), user.UserId) },
            (await reading.Commit()).Match(
                _ => throw new InvalidOperationException("Committed"),
                stale => stale.Changes));
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Commit_ReportsStaleNamingTheEntityOnce_WhenAnIdItReadAsAbsentIsFoundOnASecondRead(
        IBackend backend)
    {
        var memory = backend.Memory();
        var user = new User(Guid.NewGuid(), "Miro");
        var reading = memory.Branches().Branch();
        await reading.Recall().Vault<User>().Entity(user.UserId);
        var meddling = memory.Branches().Branch();
        await meddling.Save(user);
        await meddling.Commit();
        await reading.Recall().Vault<User>().Entity(user.UserId);
        await reading.Save(user with { Username = "Bart" });

        Assert.Equal(
            new[] { new Changed(typeof(User), user.UserId) },
            (await reading.Commit()).Match(
                _ => throw new InvalidOperationException("Committed"),
                stale => stale.Changes));
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Commit_ReportsCommitted_WhenAnIdItReadAsAbsentIsStillAbsent(IBackend backend)
    {
        var memory = backend.Memory();
        var user = new User(Guid.NewGuid(), "Miro");
        var reading = memory.Branches().Branch();
        await reading.Recall().Vault<User>().Entity(user.UserId);
        await reading.Save(user);

        Assert.True((await reading.Commit()).Match(_ => true, _ => false));
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Commit_ReportsCommitted_WhenOnlyAStreamedTypeGainedAnEntitySince(IBackend backend)
    {
        var memory = backend.Memory();
        var streaming = memory.Branches().Branch();
        await streaming.Recall().Vault<User>().All().ToListAsync();
        var meddling = memory.Branches().Branch();
        await meddling.Save(new User(Guid.NewGuid(), "Ralph"));
        await meddling.Commit();
        await streaming.Save(new User(Guid.NewGuid(), "Bart"));

        Assert.True((await streaming.Commit()).Match(_ => true, _ => false));
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Commit_ReportsCommitted_WhenTheBranchReadBackItsOwnRemoval(IBackend backend)
    {
        var memory = backend.Memory();
        var user = new User(Guid.NewGuid(), "Miro");
        var seeding = memory.Branches().Branch();
        await seeding.Save(user);
        await seeding.Commit();
        var deleting = memory.Branches().Branch();
        await deleting.Delete<User>(user.UserId);
        await deleting.Recall().Vault<User>().Entity(user.UserId);

        Assert.True((await deleting.Commit()).Match(_ => true, _ => false));
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Vault_Entity_ReturnsWhatTheOtherBranchWrote_WhenTheCommitWentStale(IBackend backend)
    {
        var memory = backend.Memory();
        var user = new User(Guid.NewGuid(), "Miro");
        var seeding = memory.Branches().Branch();
        await seeding.Save(user);
        await seeding.Commit();
        var reading = memory.Branches().Branch();
        await reading.Recall().Vault<User>().Entity(user.UserId);
        var meddling = memory.Branches().Branch();
        await meddling.Save(user with { Username = "Ralph" });
        await meddling.Commit();
        await reading.Save(user with { Username = "Bart" });
        await reading.Commit();

        Assert.Equal(
            "Ralph",
            (await memory.Recall().Vault<User>().Entity(user.UserId))
                .Match(found => found.Username, _ => throw new InvalidOperationException("NotFound")));
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Vault_Entity_ReturnsNotFound_WhenOutsideTheScope(IBackend backend)
    {
        var memory = backend.Memory();
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow);
        var branch = memory.Branches().Branch();
        await branch.Save(post);
        await branch.Commit();

        Assert.True(
            (await new ScopeMemory<Guid>(memory, new EmptyOverrides(), new EmptyScopes<Guid>().With(new AuthorScope()), Guid.NewGuid())
                .Recall().Vault<Post>()
                .Entity(post.PostId))
            .Match(_ => false, _ => true));
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Vault_All_StreamsOnlyEntitiesInsideTheScope(IBackend backend)
    {
        var memory = backend.Memory();
        var author = Guid.NewGuid();
        var branch = memory.Branches().Branch();
        await branch.Save(new Post(Guid.NewGuid(), author, "mine", 0, DateTime.UtcNow));
        await branch.Save(new Post(Guid.NewGuid(), author, "also mine", 0, DateTime.UtcNow));
        await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow));
        await branch.Commit();

        Assert.Equal(
            2,
            (await new ScopeMemory<Guid>(memory, new EmptyOverrides(), new EmptyScopes<Guid>().With(new AuthorScope()), author)
                .Recall().Vault<Post>()
                .All()
                .ToListAsync())
            .Count);
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Aggregate_Results_StreamOnlyEntitiesInsideTheScope(IBackend backend)
    {
        var memory = backend.Memory();
        var author = Guid.NewGuid();
        var branch = memory.Branches().Branch();
        await branch.Save(new Post(Guid.NewGuid(), author, "mine", 0, DateTime.UtcNow));
        await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow));
        await branch.Commit();

        Assert.Equal(
            "mine",
            (await new ScopeMemory<Guid>(memory, new EmptyOverrides(), new EmptyScopes<Guid>().With(new AuthorScope()), author)
                .Recall().Aggregate(new AllPosts())
                .ToListAsync())
            .Single().Content);
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Aggregate_Results_AreEmpty_WhenTheAuthorsPostsAreOutsideTheScope(IBackend backend)
    {
        var memory = backend.Memory();
        var reader = Guid.NewGuid();
        var stranger = new User(Guid.NewGuid(), "Ralph");
        var branch = memory.Branches().Branch();
        await branch.Save(stranger);
        await branch.Save(new Post(Guid.NewGuid(), stranger.UserId, "someone else's", 0, DateTime.UtcNow));
        await branch.Save(new Post(Guid.NewGuid(), reader, "mine", 0, DateTime.UtcNow));
        await branch.Commit();

        Assert.Empty(
            await new ScopeMemory<Guid>(memory, new EmptyOverrides(), new EmptyScopes<Guid>().With(new AuthorScope()), reader)
                .Recall().Aggregate(new UserFeed(stranger.UserId, 20))
                .ToListAsync());
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Branch_Recall_StreamsOnlyEntitiesInsideTheScope_ThroughAQuery(IBackend backend)
    {
        var memory = backend.Memory();
        var author = Guid.NewGuid();
        var seeding = memory.Branches().Branch();
        await seeding.Save(new Post(Guid.NewGuid(), author, "mine, committed", 0, DateTime.UtcNow));
        await seeding.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow));
        await seeding.Commit();
        var branch =
            new ScopeMemory<Guid>(
                    memory, new EmptyOverrides(), new EmptyScopes<Guid>().With(new AuthorScope()), author)
                .Branches()
                .Branch();
        await branch.Save(new Post(Guid.NewGuid(), author, "mine, staged", 0, DateTime.UtcNow));

        Assert.Equal(
            new[] { "mine, committed", "mine, staged" },
            (await branch.Recall().Aggregate(new AllPosts()).ToListAsync())
                .Select(post => post.Content)
                .Order());
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Branch_Recall_CountsOnlyEntitiesInsideTheScope_ThroughAQuery(IBackend backend)
    {
        var memory = backend.Memory();
        var stranger = Guid.NewGuid();
        var seeding = memory.Branches().Branch();
        await seeding.Save(new Post(Guid.NewGuid(), stranger, "someone else's", 0, DateTime.UtcNow));
        await seeding.Save(new Post(Guid.NewGuid(), stranger, "also someone else's", 0, DateTime.UtcNow));
        await seeding.Commit();

        Assert.Equal(
            0,
            await new ScopeMemory<Guid>(memory, new EmptyOverrides(), new EmptyScopes<Guid>().With(new AuthorScope()), Guid.NewGuid())
                .Branches().Branch()
                .Recall().Projection(new PostCount(stranger)));
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Projection_Result_CountsNothing_WhenTheEntitiesAreOutsideTheScope(IBackend backend)
    {
        var memory = backend.Memory();
        var author = Guid.NewGuid();
        var stranger = Guid.NewGuid();
        var branch = memory.Branches().Branch();
        await branch.Save(new Post(Guid.NewGuid(), author, "mine", 0, DateTime.UtcNow));
        await branch.Save(new Post(Guid.NewGuid(), stranger, "someone else's", 0, DateTime.UtcNow));
        await branch.Save(new Post(Guid.NewGuid(), stranger, "also someone else's", 0, DateTime.UtcNow));
        await branch.Commit();

        Assert.Equal(
            0,
            await new ScopeMemory<Guid>(memory, new EmptyOverrides(), new EmptyScopes<Guid>().With(new AuthorScope()), author)
                .Recall().Projection(new PostCount(stranger)));
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Vault_All_PushesTheScopeCondition_WhenTheScopeStatesOne(IBackend backend)
    {
        var memory = backend.Memory();
        var author = Guid.NewGuid();
        var branch = memory.Branches().Branch();
        await branch.Save(new Post(Guid.NewGuid(), author, "mine", 0, DateTime.UtcNow));
        await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow));
        await branch.Commit();

        Assert.Equal(
            "mine",
            (await new ScopeMemory<Guid>(memory, new EmptyOverrides(), new EmptyScopes<Guid>().With(new ConditionedAuthorScope()), author)
                .Recall().Vault<Post>()
                .All()
                .ToListAsync())
            .Single().Content);
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Vault_Entity_ReturnsNotFound_WhenTheBranchDeletedWhatItHadSaved(IBackend backend)
    {
        var memory = backend.Memory();
        var user = new User(Guid.NewGuid(), "Miro");
        var branch = memory.Branches().Branch();
        await branch.Save(user);
        await branch.Delete<User>(user.UserId);
        await branch.Commit();

        Assert.True((await memory.Recall().Vault<User>().Entity(user.UserId)).Match(_ => false, _ => true));
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Vault_Entity_ReturnsTheEntity_WhenTheBranchSavedWhatItHadDeleted(IBackend backend)
    {
        var memory = backend.Memory();
        var user = new User(Guid.NewGuid(), "Miro");
        var seeding = memory.Branches().Branch();
        await seeding.Save(user);
        await seeding.Commit();
        var branch = memory.Branches().Branch();
        await branch.Delete<User>(user.UserId);
        await branch.Save(user with { Username = "Ralph" });
        await branch.Commit();

        Assert.Equal(
            "Ralph",
            (await memory.Recall().Vault<User>().Entity(user.UserId))
                .Match(found => found.Username, _ => throw new InvalidOperationException("NotFound")));
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Branch_Commit_Fails_WhenAnEntitysIdIdentifiesNothing(IBackend backend)
    {
        var branch = backend.Memory().Branches().Branch();
        await branch.Save(new User(Guid.Empty, "Miro"));

        await Assert.ThrowsAnyAsync<InvalidOperationException>(() => branch.Commit());
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Vault_Matching_StreamsOnlyEntitiesSatisfyingTheCondition_WhenItNamesAnInstantInUtc(
        IBackend backend)
    {
        var memory = backend.Memory();
        var cutoff = DateTime.UtcNow;
        var branch = memory.Branches().Branch();
        await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "after", 0, cutoff.AddMinutes(1)));
        await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "before", 0, cutoff.AddMinutes(-1)));
        await branch.Commit();

        Assert.Equal(
            "after",
            (await memory.Recall().Vault<Post>().Matching(post => post.CreatedAt > cutoff).ToListAsync())
                .Single().Content);
    }
}
