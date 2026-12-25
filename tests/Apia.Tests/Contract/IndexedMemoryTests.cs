using Apia.Test.Shared.Seeding;
using System.Linq.Expressions;
using Apia.Indexes;
using Apia.Memory.Blueprint;
using Apia.Test.Shared.Theories;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Contract;

/// <summary>Tests of memories whose blueprint names indexes, on every backend.</summary>
public sealed class IndexedMemoryTests
{
    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Entities_Matching_AnswersAsAScanDoes_ThroughAnIndexOfOneMemberAndOfTwo(ITheoryMemory memories)
    {
        // These are more saves than the log of File may have. So its index has the first commit and its log the later
        // ones.
        const int SEEDED_POSTS = 300;
        const int AUTHORS = 7;
        var memory = memories.Memory(
            new EntityBlueprint<Post>(
                post => post.PostId,
                new EntityIndexes<Post>(
                    post => post.AuthorId,
                    post => new { post.Content, post.LikeCount }
                )
            )
        );
        var authors = Enumerable.Range(1, AUTHORS)
            .Select(index => Guid.ParseExact($"{index:x32}", "N"))
            .ToList();
        var posts = Enumerable.Range(1, SEEDED_POSTS)
            .Select(index =>
                new Post(
                    Guid.NewGuid(),
                    authors[index % AUTHORS],
                    index % 2 == 0 ? "even" : "odd",
                    index % 5,
                    DateTime.UnixEpoch
                )
            ).ToArray();
        await new Seeds<Post>(posts)
            .Plant(memory);
        // This read comes before the later commits, so an index that remembers what it found does so now.
        await memory.Entities<Post>()
            .Matching(post => post.AuthorId == authors[0])
            .ToListAsync();
        // Some posts change their author and content, and some are removed.
        await new Seeds<Post>(
            [
                .. posts.Take(20)
                    .Select(post => post with { AuthorId = authors[AUTHORS - 1], Content = "moved" })
            ]
        ).Plant(memory);
        await memory.Commit(async branch =>
        {
            foreach (var post in
                posts.Skip(10)
                    .Take(30)
            )
                await branch.Delete<Post>(post.PostId);
        });
        var conditions = new List<Expression<Func<Post, bool>>>
        {
            post => post.AuthorId == authors[0],
            post => post.AuthorId == authors[AUTHORS - 1],
            post =>
                authors.Take(3)
                    .ToList()
                    .Contains(post.AuthorId),
            post => post.Content == "even" && post.LikeCount == 4,
            post =>
                new[] { "odd", "moved" }
                    .Contains(post.Content),
            post => post.Content == "nowhere"
        };
        var scannedIds = new List<IReadOnlyList<Guid>>();
        var foundIds = new List<IReadOnlyList<Guid>>();
        foreach (var condition in conditions)
        {
            scannedIds.Add(
                await memory.Entities<Post>()
                    .All()
                    .Where(
                        condition.Compile()
                    ).Select(post => post.PostId)
                    .OrderBy(id => id)
                    .ToListAsync()
            );
            foundIds.Add(
                await memory.Entities<Post>()
                    .Matching(condition)
                    .Select(post => post.PostId)
                    .OrderBy(id => id)
                    .ToListAsync()
            );
        }

        Assert.Equal(scannedIds, foundIds);
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Entities_Matching_Throws_ForAnIndexThatIsNoMember(ITheoryMemory memories) => await
        Assert.ThrowsAsync<ArgumentException>(async () =>
            await memories.Memory(
                new EntityBlueprint<Post>(
                    post => post.PostId,
                    new EntityIndexes<Post>(post => post.Content.Length)
                )
            ).Entities<Post>()
                .Matching(post => post.LikeCount == 1)
                .ToListAsync()
        );
}
