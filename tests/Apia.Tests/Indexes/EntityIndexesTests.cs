using Apia.Indexes;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Indexes;

/// <summary>Tests of the indexes of one entity, given as expressions.</summary>
public sealed class EntityIndexesTests
{
    [Fact]
    public void Of_AnswersTheMember_OfAnIndexOfOneMember() =>
        Assert.Equal(
            ["AuthorId"],
            new EntityIndexes<Post>(post => post.AuthorId)
                .Of<Post>()
                .Single()
                .Members
                .Select(member => member.Name)
        );

    [Fact]
    public void Of_AnswersTheMembersInTheirOrder_OfAnAnonymousObject() =>
        Assert.Equal(
            ["LikeCount", "AuthorId"],
            new EntityIndexes<Post>(post => new { post.LikeCount, post.AuthorId })
                .Of<Post>()
                .Single()
                .Members
                .Select(member => member.Name)
        );

    [Fact]
    public void Of_AnswersEachIndex_InTheOrderGiven() =>
        Assert.Equal(
            [1, 2],
            new EntityIndexes<Post>(post => post.Content, post => new { post.AuthorId, post.CreatedAt })
                .Of<Post>()
                .Select(index => index.Members.Count)
        );

    [Fact]
    public void Of_AnswersNone_ForAnotherEntity() =>
        Assert.Empty(
            new EntityIndexes<Post>(post => post.AuthorId)
                .Of<User>()
        );

    [Fact]
    public void Of_Throws_ForAMemberOfAMember() =>
        Assert.Throws<ArgumentException>(() =>
            new EntityIndexes<Post>(post => post.Content.Length)
                .Of<Post>()
        );

    [Fact]
    public void Of_Throws_ForACall() =>
        Assert.Throws<ArgumentException>(() =>
            new EntityIndexes<Post>(post => post.Content.ToUpperInvariant())
                .Of<Post>()
        );

    [Fact]
    public void Of_Throws_ForAnAnonymousObjectHoldingAComputedValue() =>
        Assert.Throws<ArgumentException>(() =>
            new EntityIndexes<Post>(post => new { post.AuthorId, Liked = post.LikeCount + 1 })
                .Of<Post>()
        );

    [Fact]
    public void Of_ThrowsNothing_ForAnotherEntity() =>
        Assert.Empty(
            new EntityIndexes<Post>(post => post.Content.Length)
                .Of<User>()
        );

    [Fact]
    public void CreatesWithoutReadingTheExpressions() =>
        Assert.NotNull(
            new EntityIndexes<Post>(post => post.Content.Length)
        );
}
