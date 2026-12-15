using System.Linq.Expressions;
using Apia.Indexes;
using Apia.Memory;
using Apia.Memory.Blueprint;
using Apia.Test.Shared.Theories;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Contract;

/// <summary>What a memory of every backend promises when its blueprint names indexes.</summary>
public sealed class IndexedMemoryTests
{
    // More saves than File's log holds, so its index of ids keeps the first commit and its log the later ones.
    private const int SEEDED_POSTS = 300;

    private const int AUTHORS = 7;

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Entities_Matching_AnswersAsAScanDoes_ThroughAnIndexOfOneMemberAndOfTwo(ITheoryMemory memories)
    {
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
        var posts = await Seeded(memory, authors);
        // A read before the later commits lets an index that keeps what it has found keep it.
        await memory.Entities<Post>()
            .Matching(post => post.AuthorId == authors[0])
            .ToListAsync();
        await Changed(memory, posts, authors);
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

        Assert.Equal(
            await Answers(
                conditions,
                condition =>
                    memory.Entities<Post>()
                        .All()
                        .Where(
                            condition.Compile()
                        )
            ),
            await Answers(
                conditions,
                condition =>
                    memory.Entities<Post>()
                        .Matching(condition)
            )
        );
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

    /// <summary>The posts of the first commit, spread over the authors, the contents and the like counts.</summary>
    private static async Task<IReadOnlyList<Post>> Seeded(IMemory memory, IReadOnlyList<Guid> authors)
    {
        var posts = Enumerable.Range(1, SEEDED_POSTS)
            .Select(index =>
                new Post(
                    Guid.NewGuid(),
                    authors[index % AUTHORS],
                    index % 2 == 0 ? "even" : "odd",
                    index % 5,
                    DateTime.UnixEpoch
                )
            ).ToList();
        var branch = memory.NewBranch();
        foreach (var post in posts)
            await branch.Save(post);
        await branch.Commit();
        return posts;
    }

    /// <summary>Moves some posts to another author and content, and removes some, in two commits.</summary>
    private static async Task Changed(IMemory memory, IReadOnlyList<Post> posts, IReadOnlyList<Guid> authors)
    {
        var moving = memory.NewBranch();
        foreach (var post in posts.Take(20))
            await moving.Save(
                post with { AuthorId = authors[AUTHORS - 1], Content = "moved" }
            );
        await moving.Commit();
        var removing = memory.NewBranch();
        foreach (var post in
            posts.Skip(10)
                .Take(30)
        )
            await removing.Delete<Post>(post.PostId);
        await removing.Commit();
    }

    /// <summary>The ids each condition finds, in order, through the given read.</summary>
    private static async Task<IReadOnlyList<IReadOnlyList<Guid>>> Answers(
        IEnumerable<Expression<Func<Post, bool>>> conditions,
        Func<Expression<Func<Post, bool>>, IAsyncEnumerable<Post>> conditionAsPosts
    )
    {
        var answers = new List<IReadOnlyList<Guid>>();
        foreach (var condition in conditions)
            answers.Add(
                await conditionAsPosts(condition)
                    .Select(post => post.PostId)
                    .OrderBy(id => id)
                    .ToListAsync()
            );
        return answers;
    }
}
