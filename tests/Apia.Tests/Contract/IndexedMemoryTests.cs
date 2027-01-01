using Apia.Test.Shared;
using Apia.Test.Shared.Planting;
using System.Linq.Expressions;
using Apia.Indexes;
using Apia.Memory.Blueprint;
using Apia.Test.Shared.Theories;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Contract;

public sealed class IndexedMemoryTests
{
    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Entities_Matching_AnswersAsAScanDoes_ThroughAnIndexOfOneMemberAndOfTwo(ITheoryMemory memories)
    {
        const int PLANTED_POSTS = 300;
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
        var posts = Enumerable.Range(1, PLANTED_POSTS)
            .Select(index =>
                new Post(
                    Guid.NewGuid(),
                    authors[index % AUTHORS],
                    index % 2 == 0 ? "even" : "odd",
                    index % 5,
                    DateTime.UnixEpoch
                )
            ).ToArray();
        await new PlantableEntities<Post>(posts)
            .Plant(memory);
        await memory.Entities<Post>()
            .Matching(post => post.AuthorId == authors[0])
            .ToListAsync();
        await new PlantableEntities<Post>(
            [
                .. posts.Take(20)
                    .Select(post => post with { AuthorId = authors[AUTHORS - 1], Content = "moved" })
            ]
        ).Plant(memory);
        await AssertMemory.Commits(() =>
            memory.Commit(async branch =>
            {
                foreach (var post in
                    posts.Skip(10)
                        .Take(30)
                )
                    await branch.Delete<Post>(post.PostId);
            })
        );
        var scannedIds = new List<IReadOnlyList<Guid>>();
        var foundIds = new List<IReadOnlyList<Guid>>();
        foreach (var condition in
            new List<Expression<Func<Post, bool>>>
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
            }
        )
        {
            scannedIds.Add(
                await memory.Entities<Post>()
                    .All()
                    .Where(condition.Compile())
                    .Select(post => post.PostId)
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
