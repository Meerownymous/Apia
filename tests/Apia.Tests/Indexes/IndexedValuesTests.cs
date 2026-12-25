using Apia.Indexes;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Indexes;

/// <summary>Tests of which values a condition asks for in the first member of an index.</summary>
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
                new ResolvedCondition(post => post.AuthorId == author)
            ).Single()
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
                new ResolvedCondition(post => authors.Contains(post.AuthorId))
            ).Single()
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
                new ResolvedCondition(post => post.LikeCount > 2 && post.Content == "hello")
            ).Single()
                .Values
        );

    [Fact]
    public void AnswersNone_ForPartsJoinedByOr() =>
        Assert.Empty(
            new IndexedValues<Post>(
                new EntityIndexes<Post>(post => post.Content)
                    .Of<Post>(),
                new ResolvedCondition(post => post.Content == "hello" || post.Content == "hi")
            )
        );

    [Fact]
    public void AnswersNone_ForTheSecondMemberOfAnIndex() =>
        Assert.Empty(
            new IndexedValues<Post>(
                new EntityIndexes<Post>(post => new { post.AuthorId, post.Content })
                    .Of<Post>(),
                new ResolvedCondition(post => post.Content == "hello")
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
                new ResolvedCondition(post => contents.Contains(post.Content))
            )
        );
    }

    [Fact]
    public void AnswersNone_ForAContainsWithinAText() =>
        Assert.Empty(
            new IndexedValues<Post>(
                new EntityIndexes<Post>(post => post.Content)
                    .Of<Post>(),
                new ResolvedCondition(post => "hello world".Contains(post.Content))
            )
        );
}
