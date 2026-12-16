using Apia.Rules.Names;
using Microsoft.CodeAnalysis;
using Xunit;

namespace Apia.Rules.Tests.Names;

public sealed class ShortNameRuleTests
{
    [Theory]
    [InlineData("public class PostgresFeedByMemberWarp { }")]
    [InlineData("public interface IPostgresFeedByMemberWarp { }")]
    [InlineData("public class Feed { private const int MAX_FEED_POSTS_PER_PAGE = 4; }")]
    [InlineData("public class Feed { private readonly int postsOfEveryFollowedMember = 4; }")]
    [InlineData("public class Feed { public void Draw(int postsOfEveryFollowedMember) { } }")]
    [InlineData("public class Feed { public int Draw() { var postsOfEveryFollowedMember = 4; return postsOfEveryFollowedMember; } }")]
    [InlineData("public class Feed { public System.Func<int, int> Draw() => postsOfEveryFollowedMember => postsOfEveryFollowedMember; }")]
    [InlineData("public class Feed { public void DrawLatestPostsByMember() { } }")]
    [InlineData("public class SQLFeedByMemberWarpTests { [Xunit.Fact] public void Draws() { } }")]
    [InlineData("public class Feed<TPostOfFollowedMember> { }")]
    [InlineData("public enum Feed { LatestPostsByFollowedMember }")]
    [InlineData("public abstract class Feed { public abstract void DrawLatestPostsByMember(); }")]
    public void Rule_ReportsANameOfMoreThanFourWords(string snippet) =>
        Assert.Contains(
            "APIA4009",
            new ReportedIds(new ShortNameRule(), snippet)
        );

    [Theory]
    [InlineData("public class PostgresFeedWarp { }")]
    [InlineData("public class PostgresLatestFeedWarp { }")]
    [InlineData("public interface IPostgresLatestFeedWarp { }")]
    [InlineData("public class SQLIOFeedWarp { }")]
    [InlineData("public class Utf8JsonFeedWarp2 { }")]
    [InlineData("public class Feed { private const int MAX_FEED_POSTS = 4; }")]
    [InlineData("public class Feed { private readonly int _latestFeedPosts = 4; }")]
    [InlineData("public class PostgresFeedWarpTests { [Xunit.Fact] public void Draws() { } }")]
    [InlineData("public class Feed { [Xunit.Fact] public void Draw_ReportsTheLatestPosts_OfEveryMember() { } }")]
    [InlineData("public class Feed { [Xunit.Theory, Xunit.InlineData(1)] public void Draw_ReportsTheLatestPosts_OfEveryMember(int posts) { } }")]
    public void Rule_PassesANameOfFourWordsAtMost(string snippet) =>
        Assert.Empty(
            new ReportedIds(new ShortNameRule(), snippet)
        );

    [Theory]
    [InlineData("public abstract class Feed { public abstract void DrawLatestPostsByMember(); } public class PostgresFeed : Feed { public override void DrawLatestPostsByMember() { } }")]
    [InlineData("public interface IFeed { void Draw(int postsOfEveryFollowedMember); } public class PostgresFeed : IFeed { public void Draw(int postsOfEveryFollowedMember) { } }")]
    [InlineData("public interface IFeed { void DrawLatestPostsByMember(); } public class PostgresFeed : IFeed { void IFeed.DrawLatestPostsByMember() { } }")]
    public void Rule_ReportsATakenNameOnlyWhereItWasChosen(string snippet) =>
        Assert.Single(
            new ReportedIds(new ShortNameRule(), snippet)
        );

    [Fact]
    public void Rule_Warns() =>
        Assert.Equal(
            DiagnosticSeverity.Warning,
            new ShortNameRule().SupportedDiagnostics[0].DefaultSeverity
        );
}
