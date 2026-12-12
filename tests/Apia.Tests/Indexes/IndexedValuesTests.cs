using System.Linq.Expressions;
using Apia.Indexes;
using Apia.Memory.Entities;
using Apia.Memory.Store;
using Apia.Tests.Entities;
using OneOf;
using Xunit;

namespace Apia.Tests.Indexes;

/// <summary>The values conditions ask the first member of an index for.</summary>
public sealed class IndexedValuesTests
{
    [Fact]
    public void AnswersTheValue_OfAnEqualityOnTheFirstMember()
    {
        var author = Guid.NewGuid();

        Assert.Equal(
            [author],
            new IndexedValues<Post>(
                new EntityIndexes<Post>(post => new { post.AuthorId, post.CreatedAt })
                    .Of<Post>(),
                [
                    Resolved(post => post.AuthorId == author)
                ]
            )
                .Single()
                .Values
        );
    }

    [Fact]
    public void AnswersTheValues_OfAContainsOverAList()
    {
        var authors = new List<Guid> { Guid.NewGuid(), Guid.NewGuid() };

        Assert.Equal(
            authors.Cast<object>(),
            new IndexedValues<Post>(
                new EntityIndexes<Post>(post => post.AuthorId)
                    .Of<Post>(),
                [
                    Resolved(post => authors.Contains(post.AuthorId))
                ]
            )
                .Single()
                .Values
        );
    }

    [Fact]
    public void AnswersTheValue_OfOnePartJoinedByAnd() =>
        Assert.Equal(
            ["hello"],
            new IndexedValues<Post>(
                new EntityIndexes<Post>(post => post.Content)
                    .Of<Post>(),
                [
                    Resolved(post => post.LikeCount > 2 && post.Content == "hello")
                ]
            )
                .Single()
                .Values
        );

    [Fact]
    public void AnswersNone_ForPartsJoinedByOr() =>
        Assert.Empty(
            new IndexedValues<Post>(
                new EntityIndexes<Post>(post => post.Content)
                    .Of<Post>(),
                [
                    Resolved(post => post.Content == "hello" || post.Content == "hi")
                ]
            )
        );

    [Fact]
    public void AnswersNone_ForTheSecondMemberOfAnIndex() =>
        Assert.Empty(
            new IndexedValues<Post>(
                new EntityIndexes<Post>(post => new { post.AuthorId, post.Content })
                    .Of<Post>(),
                [
                    Resolved(post => post.Content == "hello")
                ]
            )
        );

    [Fact]
    public void AnswersNone_ForAContainsOverASetOfItsOwnComparer()
    {
        var contents = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "hello" };

        Assert.Empty(
            new IndexedValues<Post>(
                new EntityIndexes<Post>(post => post.Content)
                    .Of<Post>(),
                [
                    Resolved(post => contents.Contains(post.Content))
                ]
            )
        );
    }

    [Fact]
    public void AnswersNone_ForAContainsWithinAText() =>
        Assert.Empty(
            new IndexedValues<Post>(
                new EntityIndexes<Post>(post => post.Content)
                    .Of<Post>(),
                [
                    Resolved(post => "hello world".Contains(post.Content))
                ]
            )
        );

    /// <summary>The condition with every piece free of the entity standing as its value, as a memory reads it.</summary>
    private static Expression<Func<Post, bool>> Resolved(Expression<Func<Post, bool>> condition)
    {
        var noted = new List<Expression<Func<Post, bool>>>();
        new ConditionResolvingEntities<Post>(
            new ConditionNotingEntities(noted)
        )
            .Matching(condition);
        return noted.Single();
    }

    /// <summary>No entities, noting every condition they are read by.</summary>
    private sealed class ConditionNotingEntities(List<Expression<Func<Post, bool>>> noted) : IEntities<Post>
    {
        public Task<OneOf<Post, NotFound>> Entity(Guid id) =>
            Task.FromResult<OneOf<Post, NotFound>>(
                new NotFound(id)
            );

        public IAsyncEnumerable<Post> All() => AsyncEnumerable.Empty<Post>();

        public IAsyncEnumerable<Post> Matching(params Expression<Func<Post, bool>>[] conditions)
        {
            noted.AddRange(conditions);
            return AsyncEnumerable.Empty<Post>();
        }
    }
}
