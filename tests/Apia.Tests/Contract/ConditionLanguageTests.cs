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
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new Post(Guid.NewGuid(), author, "mine", 7, DateTime.UnixEpoch)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "theirs", 7, DateTime.UnixEpoch)
        );
        await branch.Commit();

        Assert.Equal(
            new[] { "mine" },
            await memory.Matching<Post>(post => post.AuthorId == author)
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
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "liked", 7, DateTime.UnixEpoch)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "unliked", 0, DateTime.UnixEpoch)
        );
        await branch.Commit();

        Assert.Equal(
            new[] { "liked" },
            await memory.Matching<Post>(post => post.LikeCount != 0)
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
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "liked", 7, DateTime.UnixEpoch)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "unliked", 1, DateTime.UnixEpoch)
        );
        await branch.Commit();

        Assert.Equal(
            new[] { "unliked" },
            await memory.Matching<Post>(post => post.LikeCount <= 3)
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
        var branch = memory.Branches()
            .Branch();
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
            await memory.Matching<Post>(post => post.AuthorId == author && post.LikeCount > 3)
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
        var branch = memory.Branches()
            .Branch();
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
                await memory.Matching<Post>(post => post.LikeCount > 3 || post.Content == "named")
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
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "liked", 7, DateTime.UnixEpoch)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "unliked", 1, DateTime.UnixEpoch)
        );
        await branch.Commit();

        Assert.Equal(
            new[] { "unliked" },
            await memory.Matching<Post>(post => !(post.LikeCount > 3))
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
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "liked", 7, DateTime.UnixEpoch)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "wanted", 1, DateTime.UnixEpoch)
        );
        await branch.Commit();

        Assert.Equal(
            new[] { "liked" },
            await memory.Matching<Post>(post => post.Content.Contains("ike"))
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
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "liked", 7, DateTime.UnixEpoch)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "wanted", 1, DateTime.UnixEpoch)
        );
        await branch.Commit();

        Assert.Equal(
            new[] { "liked" },
            await memory.Matching<Post>(post => post.Content.StartsWith("li"))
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
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "liked", 7, DateTime.UnixEpoch)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "wanted", 1, DateTime.UnixEpoch)
        );
        await branch.Commit();

        Assert.Equal(
            new[] { "liked" },
            await memory.Matching<Post>(post => post.Content.EndsWith("ked"))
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
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new Post(Guid.NewGuid(), wantedId, "wanted", 7, DateTime.UnixEpoch)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "unwanted", 7, DateTime.UnixEpoch)
        );
        await branch.Commit();

        Assert.Equal(
            new[] { "wanted" },
            await memory.Matching<Post>(post => new[] { wantedId }
                .Contains(post.AuthorId)
            )
                .Select(post => post.Content)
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
            "does not hold. The language is written down on IEntities<T>.Matching: it holds a member of " +
            "the entity read, a value, comparisons of those joined by &&, || and !, the narrowing " +
            "reads of a string, and a containment test over a collection of values. Narrow by what " +
            "the language holds and work the rest out over what the read returns, or give the query " +
            "a warp.",
            Assert.Throws<InvalidOperationException>(
                () =>
                    memories.Memory(new EmptyWarps())
                        .Matching<Post>(post => post.Content.Length > 5)
            ).Message
        );

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public void Entities_Matching_NamesTheConstruct_WhenTheConditionCountsOnAMember(IFreshMemories memories) =>
        Assert.Equal(
            "A condition on Post uses Add in (post.LikeCount + 1), which Apia's condition language " +
            "does not hold. The language is written down on IEntities<T>.Matching: it holds a member of " +
            "the entity read, a value, comparisons of those joined by &&, || and !, the narrowing " +
            "reads of a string, and a containment test over a collection of values. Narrow by what " +
            "the language holds and work the rest out over what the read returns, or give the query " +
            "a warp.",
            Assert.Throws<InvalidOperationException>(
                () =>
                    memories.Memory(new EmptyWarps())
                        .Matching<Post>(post => post.LikeCount + 1 > 4)
            ).Message
        );

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public void Entities_Matching_NamesTheConstruct_WhenTheConditionCallsAMethodOnAMember(
        IFreshMemories memories
    ) =>
        Assert.Equal(
            "A condition on Post uses String.ToUpper in post.Content.ToUpper(), which Apia's condition language " +
            "does not hold. The language is written down on IEntities<T>.Matching: it holds a member of " +
            "the entity read, a value, comparisons of those joined by &&, || and !, the narrowing " +
            "reads of a string, and a containment test over a collection of values. Narrow by what " +
            "the language holds and work the rest out over what the read returns, or give the query " +
            "a warp.",
            Assert.Throws<InvalidOperationException>(
                () =>
                    memories.Memory(new EmptyWarps())
                        .Matching<Post>(post => post.Content.ToUpper() == "LIKED")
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
            "does not hold. The language is written down on IEntities<T>.Matching: it holds a member of " +
            "the entity read, a value, comparisons of those joined by &&, || and !, the narrowing " +
            "reads of a string, and a containment test over a collection of values. Narrow by what " +
            "the language holds and work the rest out over what the read returns, or give the query " +
            "a warp.",
            Assert.Throws<InvalidOperationException>(
                () =>
                    memories.Memory(new EmptyWarps())
                        .Matching<Post>(post => new[] { "liked" }
                            .Any(content => content == post.Content)
                        )
            )
                .Message
        );

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public void Scoped_Entities_All_NamesTheConstruct_WhenTheScopeStatesSuchACondition(
        IFreshMemories memories
    ) =>
        Assert.Equal(
            "A condition on Post uses String.ToUpper in post.Content.ToUpper(), which Apia's condition language " +
            "does not hold. The language is written down on IEntities<T>.Matching: it holds a member of " +
            "the entity read, a value, comparisons of those joined by &&, || and !, the narrowing " +
            "reads of a string, and a containment test over a collection of values. Narrow by what " +
            "the language holds and work the rest out over what the read returns, or give the query " +
            "a warp.",
            Assert.Throws<InvalidOperationException>(
                () =>
                    new ScopedMemory(
                        memories.Memory(new EmptyWarps()),
                        new EmptyWarps(),
                        new EmptyScopes()
                            .With(
                                new MethodCallingAuthorScope(Guid.NewGuid())
                            )
                    )
                        .All<Post>()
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
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "liked", 7, DateTime.UnixEpoch)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "unliked", 0, DateTime.UnixEpoch)
        );
        await branch.Commit();

        Assert.Equal(
            new[] { "liked" },
            await memory.Matching<Post>(post => post.LikeCount == liked)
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
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new Post(sharedId, sharedId, "its own author", 0, DateTime.UnixEpoch)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "someone's", 0, DateTime.UnixEpoch)
        );
        await branch.Commit();

        Assert.Equal(
            new[] { "its own author" },
            await memory.Matching<Post>(post => post.PostId == post.AuthorId)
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
            "does not hold. The language is written down on IEntities<T>.Matching: it holds a member of " +
            "the entity read, a value, comparisons of those joined by &&, || and !, the narrowing " +
            "reads of a string, and a containment test over a collection of values. Narrow by what " +
            "the language holds and work the rest out over what the read returns, or give the query " +
            "a warp.",
            Assert.Throws<InvalidOperationException>(
                () =>
                    memories.Memory(new EmptyWarps())
                        .Matching<Post>(post => post.AuthorId == authors.First(named => named != Guid.Empty))
            )
                .Message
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
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new Post(Guid.NewGuid(), author, "wanted", 0, DateTime.UnixEpoch)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "unwanted", 0, DateTime.UnixEpoch)
        );
        await branch.Commit();

        Assert.Equal(
            new[] { "wanted" },
            await memory.Matching<Post>(
                post => wantedIds.Contains(post.AuthorId),
                post => alsoWanted.Contains(post.AuthorId)
            )
                .Select(post => post.Content)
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
            "does not hold. The language is written down on IEntities<T>.Matching: it holds a member of " +
            "the entity read, a value, comparisons of those joined by &&, || and !, the narrowing " +
            "reads of a string, and a containment test over a collection of values. Narrow by what " +
            "the language holds and work the rest out over what the read returns, or give the query " +
            "a warp.",
            Assert.Throws<InvalidOperationException>(
                () =>
                    memories.Memory(new EmptyWarps())
                        .Matching<Post>(post => post.Content.StartsWith("li", StringComparison.Ordinal))
            )
                .Message
        );
}
