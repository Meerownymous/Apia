using Apia.Postgres;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Postgres;

public sealed class IsKeptInColumnTests
{
    [Theory]
    [InlineData(nameof(Post.AuthorId))]
    [InlineData(nameof(Post.Content))]
    [InlineData(nameof(Post.LikeCount))]
    public void Holds_WhereTheTextOfTheMemberIsItsValue(string name) =>
        Assert.True(
            new IsKeptInColumn(
                typeof(Post).GetMember(name)
                    .Single()
            ).Holds()
        );

    [Fact]
    public void Fails_ForATime_WhoseTextHoldsMoreDigitsThanPostgres() =>
        Assert.False(
            new IsKeptInColumn(
                typeof(Post).GetMember(nameof(Post.CreatedAt))
                    .Single()
            ).Holds()
        );

    [Fact]
    public void Fails_ForACollection() =>
        Assert.False(
            new IsKeptInColumn(
                typeof(Sign).GetMember(nameof(Sign.Meanings))
                    .Single()
            ).Holds()
        );
}
