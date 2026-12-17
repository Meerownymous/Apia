using System.Reflection;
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
                Member<Post>(name)
            ).Holds()
        );

    [Fact]
    public void Fails_ForATime_WhoseTextHoldsMoreDigitsThanPostgres() =>
        Assert.False(
            new IsKeptInColumn(
                Member<Post>(nameof(Post.CreatedAt))
            ).Holds()
        );

    [Fact]
    public void Fails_ForACollection() =>
        Assert.False(
            new IsKeptInColumn(
                Member<Sign>(nameof(Sign.Meanings))
            ).Holds()
        );

    private static MemberInfo Member<T>(string name) =>
        typeof(T)
            .GetMember(name)
            .Single();
}
