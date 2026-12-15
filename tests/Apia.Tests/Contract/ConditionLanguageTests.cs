using Apia.Query;
using Apia.Memory.Scope;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Apia.Tests.Scoping;
using Xunit;

namespace Apia.Tests.Contract;

/// <summary>Apia's condition language narrows a read to the same entities on every backend and stops a construct outside it with one message.</summary>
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
        await branch.Save(
            new Post(Guid.NewGuid(), author, "mine", 7, DateTime.UnixEpoch)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "theirs", 7, DateTime.UnixEpoch)
        );
        await branch.Commit();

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
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "liked", 7, DateTime.UnixEpoch)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "unliked", 0, DateTime.UnixEpoch)
        );
        await branch.Commit();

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
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "liked", 7, DateTime.UnixEpoch)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "unliked", 1, DateTime.UnixEpoch)
        );
        await branch.Commit();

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
        await branch.Save(
            new Post(Guid.NewGuid(), author, "mine, liked", 7, DateTime.UnixEpoch)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), author, "mine, unliked", 1, DateTime.UnixEpoch)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "theirs, liked", 9, DateTime.UnixEpoch)
        );
        await branch.Commit();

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
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "liked", 7, DateTime.UnixEpoch)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "named", 0, DateTime.UnixEpoch)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "neither", 0, DateTime.UnixEpoch)
        );
        await branch.Commit();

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
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "liked", 7, DateTime.UnixEpoch)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "unliked", 1, DateTime.UnixEpoch)
        );
        await branch.Commit();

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
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "liked", 7, DateTime.UnixEpoch)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "wanted", 1, DateTime.UnixEpoch)
        );
        await branch.Commit();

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
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "liked", 7, DateTime.UnixEpoch)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "wanted", 1, DateTime.UnixEpoch)
        );
        await branch.Commit();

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
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "liked", 7, DateTime.UnixEpoch)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "wanted", 1, DateTime.UnixEpoch)
        );
        await branch.Commit();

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
        await branch.Save(
            new Post(Guid.NewGuid(), wantedId, "wanted", 7, DateTime.UnixEpoch)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "unwanted", 7, DateTime.UnixEpoch)
        );
        await branch.Commit();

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
    [ClassData(typeof(FreshMemoriesBundle))]
    public void Entities_Matching_NamesTheConstruct_WhenTheConditionComparesAMemberOfAMember(
        IFreshMemories memories
    ) =>
        Assert.Equal(
            "A condition on Post uses MemberAccess in post.Content.Length, which Apia's condition language " +
            "does not hold. The language holds a member of " +
            "the entity read, a value, comparisons of those joined by &&, || and !, the narrowing " +
            "reads of a string, a containment test over a collection of values, and Any over a member " +
            "array asking such a test of an item's Guid or string. Narrow by what the language holds " +
            "and work the rest out over what the read returns, or give the query a warp.",
            Assert.Throws<InvalidOperationException>(
                () =>
                    memories.Memory(new EmptyWarps())
                        .Entities<Post>()
                        .Matching(post => post.Content.Length > 5)
            ).Message
        );

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public void Entities_Matching_NamesTheConstruct_WhenTheConditionCountsOnAMember(IFreshMemories memories) =>
        Assert.Equal(
            "A condition on Post uses Add in (post.LikeCount + 1), which Apia's condition language " +
            "does not hold. The language holds a member of " +
            "the entity read, a value, comparisons of those joined by &&, || and !, the narrowing " +
            "reads of a string, a containment test over a collection of values, and Any over a member " +
            "array asking such a test of an item's Guid or string. Narrow by what the language holds " +
            "and work the rest out over what the read returns, or give the query a warp.",
            Assert.Throws<InvalidOperationException>(
                () =>
                    memories.Memory(new EmptyWarps())
                        .Entities<Post>()
                        .Matching(post => post.LikeCount + 1 > 4)
            ).Message
        );

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public void Entities_Matching_NamesTheConstruct_WhenTheConditionCallsAMethodOnAMember(
        IFreshMemories memories
    ) =>
        Assert.Equal(
            "A condition on Post uses String.ToUpper in post.Content.ToUpper(), which Apia's condition language " +
            "does not hold. The language holds a member of " +
            "the entity read, a value, comparisons of those joined by &&, || and !, the narrowing " +
            "reads of a string, a containment test over a collection of values, and Any over a member " +
            "array asking such a test of an item's Guid or string. Narrow by what the language holds " +
            "and work the rest out over what the read returns, or give the query a warp.",
            Assert.Throws<InvalidOperationException>(
                () =>
                    memories.Memory(new EmptyWarps())
                        .Entities<Post>()
                        .Matching(post => post.Content.ToUpper() == "LIKED")
            ).Message
        );

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public void Entities_Matching_NamesTheConstruct_WhenTheConditionAsksALambdaOverTheEntity(
        IFreshMemories memories
    ) =>
        Assert.Equal(
            "A condition on Post uses Enumerable.Any in value(System.String[]).Any(content => " +
            "(content == post.Content)), which Apia's condition language " +
            "does not hold. The language holds a member of " +
            "the entity read, a value, comparisons of those joined by &&, || and !, the narrowing " +
            "reads of a string, a containment test over a collection of values, and Any over a member " +
            "array asking such a test of an item's Guid or string. Narrow by what the language holds " +
            "and work the rest out over what the read returns, or give the query a warp.",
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public void Scoped_Entities_All_NamesTheConstruct_WhenTheScopeStatesSuchACondition(
        IFreshMemories memories
    ) =>
        Assert.Equal(
            "A condition on Post uses String.ToUpper in post.Content.ToUpper(), which Apia's condition language " +
            "does not hold. The language holds a member of " +
            "the entity read, a value, comparisons of those joined by &&, || and !, the narrowing " +
            "reads of a string, a containment test over a collection of values, and Any over a member " +
            "array asking such a test of an item's Guid or string. Narrow by what the language holds " +
            "and work the rest out over what the read returns, or give the query a warp.",
            Assert.Throws<InvalidOperationException>(
                () =>
                    new ScopedMemory(
                        memories.Memory(new EmptyWarps()),
                        new EmptyWarps(),
                        new EmptyScopes()
                            .With(
                                new MethodCallingAuthorScope(Guid.NewGuid())
                            )
                    ).Entities<Post>()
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
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "liked", 7, DateTime.UnixEpoch)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "unliked", 0, DateTime.UnixEpoch)
        );
        await branch.Commit();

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
        await branch.Save(
            new Post(sharedId, sharedId, "its own author", 0, DateTime.UnixEpoch)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "someone's", 0, DateTime.UnixEpoch)
        );
        await branch.Commit();

        Assert.Equal(
            new[] { "its own author" },
            await memory.Entities<Post>()
                .Matching(post => post.PostId == post.AuthorId)
                .Select(post => post.Content)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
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
            "array asking such a test of an item's Guid or string. Narrow by what the language holds " +
            "and work the rest out over what the read returns, or give the query a warp.",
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
        await branch.Save(
            new Post(Guid.NewGuid(), author, "wanted", 0, DateTime.UnixEpoch)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "unwanted", 0, DateTime.UnixEpoch)
        );
        await branch.Commit();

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
    [ClassData(typeof(FreshMemoriesBundle))]
    public void Entities_Matching_NamesTheConstruct_WhenAStringReadIsAskedWithAComparisonRule(
        IFreshMemories memories
    ) =>
        Assert.Equal(
            "A condition on Post uses String.StartsWith in post.Content.StartsWith(\"li\", Ordinal), " +
            "which Apia's condition language " +
            "does not hold. The language holds a member of " +
            "the entity read, a value, comparisons of those joined by &&, || and !, the narrowing " +
            "reads of a string, a containment test over a collection of values, and Any over a member " +
            "array asking such a test of an item's Guid or string. Narrow by what the language holds " +
            "and work the rest out over what the read returns, or give the query a warp.",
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
        await branch.Commit();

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
            new Album(Guid.NewGuid(), "empty", [], DayOfWeek.Friday)
        );
        await branch.Commit();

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
    [ClassData(typeof(FreshMemoriesBundle))]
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
            new Album(Guid.NewGuid(), "friday", [], DayOfWeek.Friday)
        );
        await branch.Save(
            new Album(Guid.NewGuid(), "monday", [], DayOfWeek.Monday)
        );
        await branch.Commit();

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
    public async Task Entities_Matching_StreamsTheEntitiesACollectionNames_WhenItHoldsTimesInUtc(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var instant = new DateTime(2026, 5, 1, 12, 0, 0, DateTimeKind.Utc);
        var instants = new HashSet<DateTime> { instant };
        var branch = memory.NewBranch();
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "then", 0, instant)
        );
        await branch.Save(
            new Post(
                Guid.NewGuid(),
                Guid.NewGuid(),
                "later",
                0,
                instant.AddDays(1)
            )
        );
        await branch.Commit();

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
            new Album(Guid.NewGuid(), "friday", [], DayOfWeek.Friday)
        );
        await branch.Commit();

        Assert.Empty(
            await memory.Entities<Album>()
                .Matching(album => days.Contains(album.Released))
                .ToListAsync()
        );
    }
}
