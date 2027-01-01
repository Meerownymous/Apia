using Apia.Memory.Store;
using Apia.Query;
using Apia.Memory.Scope;
using Apia.Test.Shared;
using Apia.Test.Shared.Planting;
using Apia.Tests.Backend;
using Apia.Tests.Counting;
using Apia.Tests.Entities;
using Apia.Tests.Scoping;
using Xunit;

namespace Apia.Tests.Contract;

public sealed class ConditionLanguageTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Matching_StreamsTheEntitiesOfOneAuthor_WhenTheConditionComparesAMemberToAValue(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var branch = memory.NewBranch();
        await branch.Save(new Post(Guid.NewGuid(), author, "mine", 7, DateTime.UnixEpoch));
        await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "theirs", 7, DateTime.UnixEpoch));
        await AssertBranch.Commits(() => branch.Commit());

        Assert.Equal(
            new[] { "mine" },
            await memory.Entities<Post>()
                .Matching(post => post.AuthorId == author)
                .Select(post => post.Content)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Matching_StreamsTheOtherEntities_WhenTheConditionComparesAMemberAgainstAValue(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var branch = memory.NewBranch();
        await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "liked", 7, DateTime.UnixEpoch));
        await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "unliked", 0, DateTime.UnixEpoch));
        await AssertBranch.Commits(() => branch.Commit());

        Assert.Equal(
            new[] { "liked" },
            await memory.Entities<Post>()
                .Matching(post => post.LikeCount != 0)
                .Select(post => post.Content)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Matching_StreamsTheEntitiesUpToABound_WhenTheConditionOrdersAMember(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var branch = memory.NewBranch();
        await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "liked", 7, DateTime.UnixEpoch));
        await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "unliked", 1, DateTime.UnixEpoch));
        await AssertBranch.Commits(() => branch.Commit());

        Assert.Equal(
            new[] { "unliked" },
            await memory.Entities<Post>()
                .Matching(post => post.LikeCount <= 3)
                .Select(post => post.Content)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Matching_StreamsTheEntitiesSatisfyingBoth_WhenTheConditionJoinsTwoComparisons(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var branch = memory.NewBranch();
        await branch.Save(new Post(Guid.NewGuid(), author, "mine, liked", 7, DateTime.UnixEpoch));
        await branch.Save(new Post(Guid.NewGuid(), author, "mine, unliked", 1, DateTime.UnixEpoch));
        await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "theirs, liked", 9, DateTime.UnixEpoch));
        await AssertBranch.Commits(() => branch.Commit());

        Assert.Equal(
            new[] { "mine, liked" },
            await memory.Entities<Post>()
                .Matching(post => post.AuthorId == author && post.LikeCount > 3)
                .Select(post => post.Content)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Matching_StreamsTheEntitiesSatisfyingEither_WhenTheConditionOffersTwoComparisons(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var branch = memory.NewBranch();
        await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "liked", 7, DateTime.UnixEpoch));
        await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "named", 0, DateTime.UnixEpoch));
        await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "neither", 0, DateTime.UnixEpoch));
        await AssertBranch.Commits(() => branch.Commit());

        Assert.Equal(
            2,
            (
                await memory.Entities<Post>()
                    .Matching(post => post.LikeCount > 3 || post.Content == "named")
                    .ToListAsync()
            ).Count
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Matching_StreamsTheEntitiesFailingAComparison_WhenTheConditionNegatesIt(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var branch = memory.NewBranch();
        await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "liked", 7, DateTime.UnixEpoch));
        await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "unliked", 1, DateTime.UnixEpoch));
        await AssertBranch.Commits(() => branch.Commit());

        Assert.Equal(
            new[] { "unliked" },
            await memory.Entities<Post>()
                .Matching(post => !(post.LikeCount > 3))
                .Select(post => post.Content)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Matching_StreamsTheEntitiesHoldingASubstring_WhenTheConditionAsksContains(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var branch = memory.NewBranch();
        await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "liked", 7, DateTime.UnixEpoch));
        await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "wanted", 1, DateTime.UnixEpoch));
        await AssertBranch.Commits(() => branch.Commit());

        Assert.Equal(
            new[] { "liked" },
            await memory.Entities<Post>()
                .Matching(post => post.Content.Contains("ike"))
                .Select(post => post.Content)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Matching_StreamsTheEntitiesOpeningWithAString_WhenTheConditionAsksStartsWith(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var branch = memory.NewBranch();
        await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "liked", 7, DateTime.UnixEpoch));
        await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "wanted", 1, DateTime.UnixEpoch));
        await AssertBranch.Commits(() => branch.Commit());

        Assert.Equal(
            new[] { "liked" },
            await memory.Entities<Post>()
                .Matching(post => post.Content.StartsWith("li"))
                .Select(post => post.Content)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Matching_StreamsTheEntitiesClosingWithAString_WhenTheConditionAsksEndsWith(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var branch = memory.NewBranch();
        await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "liked", 7, DateTime.UnixEpoch));
        await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "wanted", 1, DateTime.UnixEpoch));
        await AssertBranch.Commits(() => branch.Commit());

        Assert.Equal(
            new[] { "liked" },
            await memory.Entities<Post>()
                .Matching(post => post.Content.EndsWith("ked"))
                .Select(post => post.Content)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Matching_StreamsTheEntitiesACollectionNames_WhenTheConditionAsksContains(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var wantedId = Guid.NewGuid();
        var branch = memory.NewBranch();
        await branch.Save(new Post(Guid.NewGuid(), wantedId, "wanted", 7, DateTime.UnixEpoch));
        await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "unwanted", 7, DateTime.UnixEpoch));
        await AssertBranch.Commits(() => branch.Commit());

        Assert.Equal(
            new[] { "wanted" },
            await memory.Entities<Post>()
                .Matching(post => new[] { wantedId }
                    .Contains(post.AuthorId)
                ).Select(post => post.Content)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(ConditionVerifyingMemoriesBundle))]
    public void Entities_Matching_NamesTheConstruct_WhenTheConditionComparesAMemberOfAMember(
        IFreshMemories memories
    ) =>
        Assert.Equal(
            "A condition on Post uses MemberAccess in post.Content.Length, which Apia's condition language " +
            "does not hold. The language holds a member of " +
            "the entity read, a value, comparisons of those joined by &&, || and !, the narrowing " +
            "reads of a string, a containment test over a collection of values, and Any over a member " +
            "array, alone or asking such a test of an item's Guid or string. Narrow by what the language holds " +
            "and work the rest out over what the read returns, allow unwarped filtering with " +
            "new EntityBlueprint<Post>(…).AllowingUnwarpedFiltering(), or give the query a warp.",
            Assert.Throws<InvalidOperationException>(
                () =>
                    memories.Memory(new EmptyWarps())
                        .Entities<Post>()
                        .Matching(post => post.Content.Length > 5)
            ).Message
        );

    [SkippableTheory]
    [ClassData(typeof(ConditionVerifyingMemoriesBundle))]
    public void Entities_Matching_NamesTheConstruct_WhenTheConditionCountsOnAMember(IFreshMemories memories) =>
        Assert.Equal(
            "A condition on Post uses Add in (post.LikeCount + 1), which Apia's condition language " +
            "does not hold. The language holds a member of " +
            "the entity read, a value, comparisons of those joined by &&, || and !, the narrowing " +
            "reads of a string, a containment test over a collection of values, and Any over a member " +
            "array, alone or asking such a test of an item's Guid or string. Narrow by what the language holds " +
            "and work the rest out over what the read returns, allow unwarped filtering with " +
            "new EntityBlueprint<Post>(…).AllowingUnwarpedFiltering(), or give the query a warp.",
            Assert.Throws<InvalidOperationException>(
                () =>
                    memories.Memory(new EmptyWarps())
                        .Entities<Post>()
                        .Matching(post => post.LikeCount + 1 > 4)
            ).Message
        );

    [SkippableTheory]
    [ClassData(typeof(ConditionVerifyingMemoriesBundle))]
    public void Entities_Matching_NamesTheConstruct_WhenTheConditionCallsAMethodOnAMember(
        IFreshMemories memories
    ) =>
        Assert.Equal(
            "A condition on Post uses String.ToUpper in post.Content.ToUpper(), which Apia's condition language " +
            "does not hold. The language holds a member of " +
            "the entity read, a value, comparisons of those joined by &&, || and !, the narrowing " +
            "reads of a string, a containment test over a collection of values, and Any over a member " +
            "array, alone or asking such a test of an item's Guid or string. Narrow by what the language holds " +
            "and work the rest out over what the read returns, allow unwarped filtering with " +
            "new EntityBlueprint<Post>(…).AllowingUnwarpedFiltering(), or give the query a warp.",
            Assert.Throws<InvalidOperationException>(
                () =>
                    memories.Memory(new EmptyWarps())
                        .Entities<Post>()
                        .Matching(post => post.Content.ToUpper() == "LIKED")
            ).Message
        );

    [SkippableTheory]
    [ClassData(typeof(ConditionVerifyingMemoriesBundle))]
    public void Entities_Matching_NamesTheConstruct_WhenTheConditionAsksALambdaOverTheEntity(
        IFreshMemories memories
    ) =>
        Assert.Equal(
            "A condition on Post uses Enumerable.Any in value(System.String[]).Any(content => " +
            "(content == post.Content)), which Apia's condition language " +
            "does not hold. The language holds a member of " +
            "the entity read, a value, comparisons of those joined by &&, || and !, the narrowing " +
            "reads of a string, a containment test over a collection of values, and Any over a member " +
            "array, alone or asking such a test of an item's Guid or string. Narrow by what the language holds " +
            "and work the rest out over what the read returns, allow unwarped filtering with " +
            "new EntityBlueprint<Post>(…).AllowingUnwarpedFiltering(), or give the query a warp.",
            Assert.Throws<InvalidOperationException>(
                () =>
                    memories.Memory(new EmptyWarps())
                        .Entities<Post>()
                        .Matching(post => new[] { "liked" }
                            .Any(content => content == post.Content)
                        )
            ).Message
        );

    [SkippableTheory]
    [ClassData(typeof(ConditionVerifyingMemoriesBundle))]
    public void Scoped_Entities_All_NamesTheConstruct_WhenTheScopeStatesSuchACondition(
        IFreshMemories memories
    ) =>
        Assert.Equal(
            "A condition on Post uses String.ToUpper in post.Content.ToUpper(), which Apia's condition language " +
            "does not hold. The language holds a member of " +
            "the entity read, a value, comparisons of those joined by &&, || and !, the narrowing " +
            "reads of a string, a containment test over a collection of values, and Any over a member " +
            "array, alone or asking such a test of an item's Guid or string. Narrow by what the language holds " +
            "and work the rest out over what the read returns, allow unwarped filtering with " +
            "new EntityBlueprint<Post>(…).AllowingUnwarpedFiltering(), or give the query a warp.",
            Assert.Throws<InvalidOperationException>(
                () =>
                    memories.Memory(new EmptyWarps())
                        .Scoped(new MethodCallingAuthorScopes(Guid.NewGuid()))
                        .Entities<Post>()
                        .All()
            ).Message
        );

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Matching_StreamsTheEntitiesAWiderValueNames_WhenTheConditionConvertsAMember(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        long liked = 7;
        var branch = memory.NewBranch();
        await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "liked", 7, DateTime.UnixEpoch));
        await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "unliked", 0, DateTime.UnixEpoch));
        await AssertBranch.Commits(() => branch.Commit());

        Assert.Equal(
            new[] { "liked" },
            await memory.Entities<Post>()
                .Matching(post => post.LikeCount == liked)
                .Select(post => post.Content)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Matching_StreamsTheEntitiesHoldingOneValueTwice_WhenTheConditionComparesTwoMembers(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var sharedId = Guid.NewGuid();
        var branch = memory.NewBranch();
        await branch.Save(new Post(sharedId, sharedId, "its own author", 0, DateTime.UnixEpoch));
        await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "someone's", 0, DateTime.UnixEpoch));
        await AssertBranch.Commits(() => branch.Commit());

        Assert.Equal(
            new[] { "its own author" },
            await memory.Entities<Post>()
                .Matching(post => post.PostId == post.AuthorId)
                .Select(post => post.Content)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(ConditionVerifyingMemoriesBundle))]
    public void Entities_Matching_NamesTheConstruct_WhenTheConditionAsksALambdaOverValues(
        IFreshMemories memories
    )
    {
        var authors = new[] { Guid.Empty, Guid.NewGuid() };

        Assert.Equal(
            "A condition on Post uses Enumerable.First in value(System.Guid[]).First(named => " +
            "(named != 00000000-0000-0000-0000-000000000000)), which Apia's condition language " +
            "does not hold. The language holds a member of " +
            "the entity read, a value, comparisons of those joined by &&, || and !, the narrowing " +
            "reads of a string, a containment test over a collection of values, and Any over a member " +
            "array, alone or asking such a test of an item's Guid or string. Narrow by what the language holds " +
            "and work the rest out over what the read returns, allow unwarped filtering with " +
            "new EntityBlueprint<Post>(…).AllowingUnwarpedFiltering(), or give the query a warp.",
            Assert.Throws<InvalidOperationException>(
                () =>
                    memories.Memory(new EmptyWarps())
                        .Entities<Post>()
                        .Matching(post => post.AuthorId == authors.First(named => named != Guid.Empty))
            ).Message
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Matching_StreamsTheEntitiesAListNames_WhenTheConditionAsksContains(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var wantedIds = new List<Guid> { author };
        var alsoWanted = new HashSet<Guid> { author };
        var branch = memory.NewBranch();
        await branch.Save(new Post(Guid.NewGuid(), author, "wanted", 0, DateTime.UnixEpoch));
        await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "unwanted", 0, DateTime.UnixEpoch));
        await AssertBranch.Commits(() => branch.Commit());

        Assert.Equal(
            new[] { "wanted" },
            await memory.Entities<Post>()
                .Matching(
                    post => wantedIds.Contains(post.AuthorId),
                    post => alsoWanted.Contains(post.AuthorId)
                ).Select(post => post.Content)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(ConditionVerifyingMemoriesBundle))]
    public void Entities_Matching_NamesTheConstruct_WhenAStringReadIsAskedWithAComparisonRule(
        IFreshMemories memories
    ) =>
        Assert.Equal(
            "A condition on Post uses String.StartsWith in post.Content.StartsWith(\"li\", Ordinal), " +
            "which Apia's condition language " +
            "does not hold. The language holds a member of " +
            "the entity read, a value, comparisons of those joined by &&, || and !, the narrowing " +
            "reads of a string, a containment test over a collection of values, and Any over a member " +
            "array, alone or asking such a test of an item's Guid or string. Narrow by what the language holds " +
            "and work the rest out over what the read returns, allow unwarped filtering with " +
            "new EntityBlueprint<Post>(…).AllowingUnwarpedFiltering(), or give the query a warp.",
            Assert.Throws<InvalidOperationException>(
                () =>
                    memories.Memory(new EmptyWarps())
                        .Entities<Post>()
                        .Matching(post => post.Content.StartsWith("li", StringComparison.Ordinal))
            ).Message
        );

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Matching_StreamsTheEntitiesWithAnItemTheIdsName_WhenTheConditionAsksAny(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var trackId = Guid.NewGuid();
        var wantedIds = new HashSet<Guid> { trackId };
        var branch = memory.NewBranch();
        await branch.Save(
            new Album(
                Guid.NewGuid(),
                "wanted",
                [
                    new Track(Guid.NewGuid(), "Dusk"),
                    new Track(trackId, "Dawn")
                ],
                DayOfWeek.Friday
            )
        );
        await branch.Save(
            new Album(
                Guid.NewGuid(),
                "unwanted",
                [
                    new Track(Guid.NewGuid(), "Dawn")
                ],
                DayOfWeek.Friday
            )
        );
        await AssertBranch.Commits(() => branch.Commit());

        Assert.Equal(
            ["wanted"],
            await memory.Entities<Album>()
                .Matching(album => album.Tracks.Any(track => wantedIds.Contains(track.TrackId)))
                .Select(album => album.Title)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Matching_StreamsTheEntitiesWithoutAnItemTheStringsName_WhenTheConditionNegatesAny(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var names = new[] { "Dawn" };
        var branch = memory.NewBranch();
        await branch.Save(
            new Album(
                Guid.NewGuid(),
                "holding",
                [
                    new Track(Guid.NewGuid(), "Dawn")
                ],
                DayOfWeek.Friday
            )
        );
        await branch.Save(
            new Album(
                Guid.NewGuid(),
                "empty",
                [],
                DayOfWeek.Friday
            )
        );
        await AssertBranch.Commits(() => branch.Commit());

        Assert.Equal(
            ["empty"],
            await memory.Entities<Album>()
                .Matching(album => !album.Tracks.Any(track => names.Contains(track.Name)))
                .Select(album => album.Title)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Matching_StreamsTheEntitiesWithAnItem_WhenAnyAsksNothing(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        await new PlantableEntities<Seat>(
            new Seat(Guid.NewGuid(), "taken", [Guid.NewGuid()]),
            new Seat(Guid.NewGuid(), "free", [])
        ).Plant(memory);

        Assert.Equal(
            ["taken"],
            await memory.Entities<Seat>()
                .Matching(seat => seat.Guests.Any())
                .Select(seat => seat.Label)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Matching_StreamsTheEntitiesWithoutAnItem_WhenTheConditionNegatesAnAnyThatAsksNothing(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        await new PlantableEntities<Seat>(
            new Seat(Guid.NewGuid(), "taken", [Guid.NewGuid()]),
            new Seat(Guid.NewGuid(), "free", [])
        ).Plant(memory);

        Assert.Equal(
            ["free"],
            await memory.Entities<Seat>()
                .Matching(seat => !seat.Guests.Any())
                .Select(seat => seat.Label)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Scoped_Entities_All_StreamsTheEntitiesWithAnItem_WhenTheScopeAsksAny(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        await new PlantableEntities<Seat>(
            new Seat(Guid.NewGuid(), "taken", [Guid.NewGuid()]),
            new Seat(Guid.NewGuid(), "free", [])
        ).Plant(memory);

        Assert.Equal(
            ["taken"],
            await memory.Scoped(new EntityScopes<Seat>(seat => seat.Guests.Any()))
                .Entities<Seat>()
                .All()
                .Select(seat => seat.Label)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Scoped_Entities_All_StreamsTheEntitiesWithoutAnItem_WhenTheScopeNegatesAny(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        await new PlantableEntities<Seat>(
            new Seat(Guid.NewGuid(), "taken", [Guid.NewGuid()]),
            new Seat(Guid.NewGuid(), "free", [])
        ).Plant(memory);

        Assert.Equal(
            ["free"],
            await memory.Scoped(new EntityScopes<Seat>(seat => !seat.Guests.Any()))
                .Entities<Seat>()
                .All()
                .Select(seat => seat.Label)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Matching_CombinesAnAnyThatAsksNothing_WithAComparison(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        await new PlantableEntities<Album>(
            new Album(Guid.NewGuid(), "Dawn", [], DayOfWeek.Friday),
            new Album(Guid.NewGuid(), "Dusk", [], DayOfWeek.Friday),
            new Album(
                Guid.NewGuid(),
                "Dawn",
                [
                    new Track(Guid.NewGuid(), "one")
                ],
                DayOfWeek.Monday
            )
        ).Plant(memory);

        Assert.Equal(
            [DayOfWeek.Friday],
            await memory.Entities<Album>()
                .Matching(album => album.Title == "Dawn" && !album.Tracks.Any())
                .Select(album => album.Released)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(ConditionVerifyingMemoriesBundle))]
    public void Entities_Matching_NamesTheConstruct_WhenAnyAsksAComparisonOfTheItem(
        IFreshMemories memories
    ) =>
        Assert.StartsWith(
            "A condition on Album uses Enumerable.Any in album.Tracks.Any(",
            Assert.Throws<InvalidOperationException>(
                () =>
                    memories.Memory(new EmptyWarps())
                        .Entities<Album>()
                        .Matching(album => album.Tracks.Any(track => track.Name == "Dawn"))
            ).Message
        );

    [SkippableTheory]
    [ClassData(typeof(ConditionVerifyingMemoriesBundle))]
    public void Entities_Matching_NamesTheConstruct_WhenAnyAsksForAMemberOfTheEntityItself(
        IFreshMemories memories
    ) =>
        Assert.StartsWith(
            "A condition on Album uses Enumerable.Any in album.Tracks.Any(",
            Assert.Throws<InvalidOperationException>(
                () =>
                    memories.Memory(new EmptyWarps())
                        .Entities<Album>()
                        .Matching(album => album.Tracks.Any(_ => new[] { "Dawn" }
                            .Contains(album.Title)
                        ))
            ).Message
        );

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Matching_StreamsTheEntitiesACollectionNames_WhenItHoldsValuesOfAnEnum(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var days = new HashSet<DayOfWeek> { DayOfWeek.Friday, DayOfWeek.Sunday };
        var branch = memory.NewBranch();
        await branch.Save(
            new Album(
                Guid.NewGuid(),
                "friday",
                [],
                DayOfWeek.Friday
            )
        );
        await branch.Save(
            new Album(
                Guid.NewGuid(),
                "monday",
                [],
                DayOfWeek.Monday
            )
        );
        await AssertBranch.Commits(() => branch.Commit());

        Assert.Equal(
            ["friday"],
            await memory.Entities<Album>()
                .Matching(album => days.Contains(album.Released))
                .Select(album => album.Title)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Matching_StreamsTheEntitiesACollectionNames_WhenEnumerableSearchesItForAValueOfAnEnum(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var days = new HashSet<DayOfWeek> { DayOfWeek.Friday, DayOfWeek.Sunday };
        var branch = memory.NewBranch();
        await branch.Save(
            new Album(
                Guid.NewGuid(),
                "friday",
                [],
                DayOfWeek.Friday
            )
        );
        await branch.Save(
            new Album(
                Guid.NewGuid(),
                "monday",
                [],
                DayOfWeek.Monday
            )
        );
        await AssertBranch.Commits(() => branch.Commit());

        Assert.Equal(
            ["friday"],
            await memory.Entities<Album>()
                .Matching(album => Enumerable.Contains(days, album.Released))
                .Select(album => album.Title)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Matching_StreamsTheEntitiesACollectionNames_WhenItHoldsTimesInUtc(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var instant = new DateTime(2026, 5, 1, 12, 0, 0, DateTimeKind.Utc);
        var instants = new HashSet<DateTime> { instant };
        var branch = memory.NewBranch();
        await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "then", 0, instant));
        await branch.Save(
            new Post(
                Guid.NewGuid(),
                Guid.NewGuid(),
                "later",
                0,
                instant.AddDays(1)
            )
        );
        await AssertBranch.Commits(() => branch.Commit());

        Assert.Equal(
            ["then"],
            await memory.Entities<Post>()
                .Matching(post => instants.Contains(post.CreatedAt))
                .Select(post => post.Content)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Matching_StreamsNothing_WhenTheCollectionOfAnEnumIsEmpty(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var days = new HashSet<DayOfWeek>();
        var branch = memory.NewBranch();
        await branch.Save(
            new Album(
                Guid.NewGuid(),
                "friday",
                [],
                DayOfWeek.Friday
            )
        );
        await AssertBranch.Commits(() => branch.Commit());

        Assert.Empty(
            await memory.Entities<Album>()
                .Matching(album => days.Contains(album.Released))
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(UnwarpedFilteringMemoriesBundle))]
    public async Task Entities_Matching_FiltersTheEntities_WhenTheConditionComparesAMemberOfAMember(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        await new PlantableEntities<Post>(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "short", 0, DateTime.UnixEpoch),
            new Post(Guid.NewGuid(), Guid.NewGuid(), "a longer one", 0, DateTime.UnixEpoch)
        ).Plant(memory);

        Assert.Equal(
            ["a longer one"],
            await memory.Entities<Post>()
                .Matching(post => post.Content.Length > 5)
                .Select(post => post.Content)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(UnwarpedFilteringMemoriesBundle))]
    public async Task Entities_Matching_FiltersTheEntities_WhenTheConditionCountsOnAMember(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        await new PlantableEntities<Post>(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "liked", 7, DateTime.UnixEpoch),
            new Post(Guid.NewGuid(), Guid.NewGuid(), "unliked", 1, DateTime.UnixEpoch)
        ).Plant(memory);

        Assert.Equal(
            ["liked"],
            await memory.Entities<Post>()
                .Matching(post => post.LikeCount + 1 > 4)
                .Select(post => post.Content)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(UnwarpedFilteringMemoriesBundle))]
    public async Task Entities_Matching_FiltersTheEntities_WhenTheConditionCallsAMethodOnAMember(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        await new PlantableEntities<Post>(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "liked", 0, DateTime.UnixEpoch),
            new Post(Guid.NewGuid(), Guid.NewGuid(), "other", 0, DateTime.UnixEpoch)
        ).Plant(memory);

        Assert.Equal(
            ["liked"],
            await memory.Entities<Post>()
                .Matching(post => post.Content.ToUpper() == "LIKED")
                .Select(post => post.Content)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(UnwarpedFilteringMemoriesBundle))]
    public async Task Entities_Matching_FiltersTheEntities_WhenTheConditionAsksALambdaOverTheEntity(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        await new PlantableEntities<Post>(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "liked", 0, DateTime.UnixEpoch),
            new Post(Guid.NewGuid(), Guid.NewGuid(), "other", 0, DateTime.UnixEpoch)
        ).Plant(memory);

        Assert.Equal(
            ["liked"],
            await memory.Entities<Post>()
                .Matching(post => new[] { "liked" }
                    .Any(content => content == post.Content)
                ).Select(post => post.Content)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(UnwarpedFilteringMemoriesBundle))]
    public async Task Entities_Matching_FiltersTheEntities_WhenTheConditionAsksALambdaOverValues(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var authors = new[] { Guid.Empty, author };
        await new PlantableEntities<Post>(
            new Post(Guid.NewGuid(), author, "mine", 0, DateTime.UnixEpoch),
            new Post(Guid.NewGuid(), Guid.NewGuid(), "theirs", 0, DateTime.UnixEpoch)
        ).Plant(memory);

        Assert.Equal(
            ["mine"],
            await memory.Entities<Post>()
                .Matching(post => post.AuthorId == authors.First(named => named != Guid.Empty))
                .Select(post => post.Content)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(UnwarpedFilteringMemoriesBundle))]
    public async Task Entities_Matching_FiltersTheEntities_WhenAStringReadIsAskedWithAComparisonRule(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        await new PlantableEntities<Post>(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "liked", 0, DateTime.UnixEpoch),
            new Post(Guid.NewGuid(), Guid.NewGuid(), "unliked", 0, DateTime.UnixEpoch)
        ).Plant(memory);

        Assert.Equal(
            ["liked"],
            await memory.Entities<Post>()
                .Matching(post => post.Content.StartsWith("li", StringComparison.Ordinal))
                .Select(post => post.Content)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(UnwarpedFilteringMemoriesBundle))]
    public async Task Scoped_Entities_All_FiltersTheEntities_WhenTheScopeStatesSuchACondition(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        await new PlantableEntities<Post>(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "mine", 0, DateTime.UnixEpoch),
            new Post(Guid.NewGuid(), Guid.NewGuid(), "theirs", 0, DateTime.UnixEpoch)
        ).Plant(memory);

        Assert.Equal(
            ["mine"],
            await memory
                .Scoped(new MethodCallingAuthorScopes(Guid.NewGuid()))
                .Entities<Post>()
                .All()
                .Select(post => post.Content)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(AlbumFilteringMemoriesBundle))]
    public async Task Entities_Matching_FiltersTheEntities_WhenAnyAsksAComparisonOfTheItem(
        Apia.Test.Shared.Backends.IFreshMemories memories
    )
    {
        var memory = memories.Memory();
        await new PlantableEntities<Album>(
            new Album(
                Guid.NewGuid(),
                "holding",
                [
                    new Track(Guid.NewGuid(), "Dawn")
                ],
                DayOfWeek.Friday
            ),
            new Album(
                Guid.NewGuid(),
                "lacking",
                [
                    new Track(Guid.NewGuid(), "Dusk")
                ],
                DayOfWeek.Friday
            )
        ).Plant(memory);

        Assert.Equal(
            ["holding"],
            await memory.Entities<Album>()
                .Matching(album => album.Tracks.Any(track => track.Name == "Dawn"))
                .Select(album => album.Title)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(AlbumFilteringMemoriesBundle))]
    public async Task Entities_Matching_FiltersTheEntities_WhenAnyAsksForAMemberOfTheEntityItself(
        Apia.Test.Shared.Backends.IFreshMemories memories
    )
    {
        var memory = memories.Memory();
        await new PlantableEntities<Album>(
            new Album(
                Guid.NewGuid(),
                "Dawn",
                [
                    new Track(Guid.NewGuid(), "Dusk")
                ],
                DayOfWeek.Friday
            ),
            new Album(
                Guid.NewGuid(),
                "Dawn",
                [],
                DayOfWeek.Friday
            ),
            new Album(
                Guid.NewGuid(),
                "Noon",
                [
                    new Track(Guid.NewGuid(), "Dusk")
                ],
                DayOfWeek.Friday
            )
        ).Plant(memory);

        Assert.Equal(
            ["Dawn"],
            await memory.Entities<Album>()
                .Matching(album => album.Tracks.Any(_ => new[] { "Dawn" }
                    .Contains(album.Title)
                )).Select(album => album.Title)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(UnwarpedFilteringMemoriesBundle))]
    public async Task Entities_Matching_StreamsTheFilteredEntitiesAscendingById(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var posts = Enumerable.Range(0, 12)
            .Select(index =>
                new Post(Guid.NewGuid(), Guid.NewGuid(), $"post number {index}", index, DateTime.UnixEpoch)
            ).ToArray();
        await new PlantableEntities<Post>(posts)
            .Plant(memory);

        Assert.Equal(
            posts.Where(post => post.LikeCount % 2 == 0)
                .OrderBy(post => post.PostId)
                .Select(post => post.PostId),
            await memory.Entities<Post>()
                .Matching(post => post.LikeCount % 2 == 0)
                .Select(post => post.PostId)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(UnwarpedFilteringMemoriesBundle))]
    public async Task EntitiesOfBranch_Matching_FiltersTheStoredAndTheStagedEntities(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var stored = new Post(Guid.NewGuid(), Guid.NewGuid(), "a stored long one", 0, DateTime.UnixEpoch);
        var staged = new Post(Guid.NewGuid(), Guid.NewGuid(), "a staged long one", 0, DateTime.UnixEpoch);
        await new PlantableEntities<Post>(
            stored,
            new Post(Guid.NewGuid(), Guid.NewGuid(), "short", 0, DateTime.UnixEpoch)
        ).Plant(memory);
        var branch = memory.NewBranch();
        await branch.Save(staged);
        await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "tiny", 0, DateTime.UnixEpoch));

        Assert.Equal(
            new[] { stored, staged }
                .OrderBy(post => post.PostId)
                .Select(post => post.Content),
            await branch.Entities<Post>()
                .Matching(post => post.Content.Length > 5)
                .Select(post => post.Content)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(UnwarpedFilteringMemoriesBundle))]
    public async Task Commit_ReportsStaleNamingTheRead_WhenAnotherBranchChangedWhatTheBranchFiltered(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var askingBranch = memory.NewBranch();
        await askingBranch.Entities<Post>()
            .Matching(post => post.Content.Length > 5)
            .ToListAsync();
        var meddlingBranch = memory.NewBranch();
        await meddlingBranch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "a long thought", 0, DateTime.UnixEpoch));
        await AssertBranch.Commits(() => meddlingBranch.Commit());
        await askingBranch.Save(new User(Guid.NewGuid(), "Ada"));

        Assert.Equal(
            "MatchingEntitiesQuery { Entity = Apia.Tests.Entities.Post, Conditions = [post => (post.Content.Length > 5)] }",
            await askingBranch.Commit()
                .Match(
                    _ => "Committed",
                    stale => stale.Answers.Single().Query
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(ConditionVerifyingMemoriesBundle))]
    public async Task Entities_Matching_ReadsTheStoreByThePartInTheLanguageAlone_WhenTheBlueprintAllowsFiltering(
        IFreshMemories memories
    )
    {
        var askedConditions = new List<string>();
        var author = Guid.NewGuid();
        await memories
            .Memory(
                new EmptyWarps(),
                [
                    new ConditionNotingFeature(askedConditions),
                    new UnwarpedFilteringFeature()
                ]
            ).Entities<Post>()
            .Matching(post => post.AuthorId == author && post.Content.Length > 100)
            .ToListAsync();

        Assert.Equal(
            [$"post => (post.AuthorId == {author})"],
            askedConditions.Distinct()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(ConditionVerifyingMemoriesBundle))]
    public async Task Entities_Matching_ReadsAllEntities_WhenNoPartIsInTheLanguage(IFreshMemories memories)
    {
        var allReads = new List<Type>();
        await memories
            .Memory(
                new EmptyWarps(),
                [
                    new AllReadNotingFeature(allReads),
                    new UnwarpedFilteringFeature()
                ]
            ).Entities<Post>()
            .Matching(post => post.Content.Length > 100)
            .ToListAsync();

        Assert.Contains(typeof(Post), allReads);
    }

    [SkippableTheory]
    [ClassData(typeof(ConditionVerifyingMemoriesBundle))]
    public async Task EntitiesOfBranch_Matching_NamesTheConstruct_WhenTheConditionComparesAMemberOfAMember(
        IFreshMemories memories
    ) =>
        Assert.StartsWith(
            "A condition on Post uses MemberAccess in post.Content.Length, which Apia's condition language",
            (
                await Assert.ThrowsAsync<InvalidOperationException>(async () =>
                    await memories.Memory(new EmptyWarps())
                        .NewBranch()
                        .Entities<Post>()
                        .Matching(post => post.Content.Length > 5)
                        .ToListAsync()
                )
            ).Message
        );
}
