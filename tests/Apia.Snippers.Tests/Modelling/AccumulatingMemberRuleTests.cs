using Apia.Modelling;
using Snippers.Boilerplate.Testing;
using Xunit;

namespace Apia.Snippers.Tests.Modelling;

public sealed class AccumulatingMemberRuleTests
{
    [Theory]
    [InlineData("post with { Likes = post.Likes + 1 }")]
    [InlineData("post with { Likes = post.Likes - 1 }")]
    [InlineData("post with { Likes = 1 + post.Likes }")]
    [InlineData("post with { Likes = Math.Max(0, post.Likes - 1) }")]
    [InlineData("post with { Likes = title == \"\" ? post.Likes : post.Likes + 1 }")]
    [InlineData("post with { Rating = (post.Rating ?? 0m) + 1m }")]
    [InlineData("post with { Title = title, Likes = post.Likes + 1 }")]
    public void Rule_ReportsANumberMadeFromItsOldValue(string changedPost) =>
        Assert.Equal(
            ["APIA7001_AccumulatingMember"],
            new ReportedIds(
                new AccumulatingMemberRule(),
                new SaveSnippet(changedPost)
                    .Code()
            )
        );

    [Theory]
    [InlineData("post with { LikedBy = post.LikedBy.Append(title).ToArray() }")]
    [InlineData("post with { LikedBy = [..post.LikedBy, title] }")]
    [InlineData("post with { LikedBy = post.LikedBy.Where(name => name != title).ToList() }")]
    [InlineData("post with { LikedBy = new List<string>(post.LikedBy) { title } }")]
    [InlineData("post with { LikedBy = post.LikedBy.Contains(title) ? post.LikedBy : [..post.LikedBy, title] }")]
    [InlineData("post with { Votes = new Dictionary<string, int>(post.Votes).ToImmutableDictionary() }")]
    [InlineData("post with { Votes = post.Votes.SetItem(title, post.Votes[title] + 1) }")]
    public void Rule_ReportsACollectionMadeFromItsOldValue(string changedPost) =>
        Assert.Equal(
            ["APIA7001_AccumulatingMember"],
            new ReportedIds(
                new AccumulatingMemberRule(),
                new SaveSnippet(changedPost)
                    .Code()
            )
        );

    [Theory]
    [InlineData("post with { Title = title }")]
    [InlineData("post with { Title = post.Title + title }")]
    [InlineData("post with { Title = post.Title.Trim() }")]
    [InlineData("post with { Hidden = !post.Hidden }")]
    [InlineData("post with { Due = post.Due + TimeSpan.FromDays(1) }")]
    [InlineData("post with { Likes = 0 }")]
    [InlineData("post with { Likes = post.Likes }")]
    [InlineData("post with { Likes = post.LikedBy.Count + 1 }")]
    [InlineData("post with { Likes = post.Likes + 1 > 9 ? 9 : 0 }")]
    [InlineData("post with { LikedBy = post.LikedBy }")]
    [InlineData("post with { LikedBy = new[] { title } }")]
    [InlineData("post with { LikedBy = post.LikedBy.SequenceEqual(new[] { title }) ? post.LikedBy : new[] { title } }")]
    [InlineData("post with { Likes = new Post().Likes + 1 }")]
    public void Rule_PassesAMemberMadeOfNewValues(string changedPost) =>
        Assert.Empty(
            new ReportedIds(
                new AccumulatingMemberRule(),
                new SaveSnippet(changedPost)
                    .Code()
            )
        );

    [Theory]
    [InlineData("public Counter Next() => this with { Sum = this.Sum + 1 };")]
    [InlineData("public Counter Next() => this with { Sum = Sum + 1 };")]
    [InlineData("public Counter Next() => (this with { Sum = Sum + 1 });")]
    public void Rule_ReportsAnEntityThatChangesItself(string method) =>
        Assert.Equal(
            ["APIA7001_AccumulatingMember"],
            new ReportedIds(
                new AccumulatingMemberRule(),
                new SaveSnippet(
                    "post",
                    $$"""
                    public sealed record Counter(int Sum) { {{method}} }
                    public sealed class Counting(IBranch branch) { public Task Run(Counter counter) => branch.Save(counter.Next()); }
                    """
                ).Code()
            )
        );

    [Fact]
    public void Rule_ReportsAnInheritedMember() =>
        Assert.Equal(
            ["APIA7001_AccumulatingMember"],
            new ReportedIds(
                new AccumulatingMemberRule(),
                new SaveSnippet(
                    "post",
                    """
                    public abstract record Counted { public int Sum { get; init; } }
                    public sealed record Tally : Counted;
                    public sealed class Counting(IBranch branch)
                    {
                        public Task Run(Tally tally) => branch.Save(tally with { Sum = tally.Sum + 1 });
                    }
                    """
                ).Code()
            )
        );

    [Theory]
    [InlineData("var likes = post.Likes + 1; await branch.Save(post with { Likes = likes });")]
    [InlineData("var names = post.LikedBy.ToList(); names.Add(\"ada\"); await branch.Save(post with { LikedBy = names });")]
    public void Rule_ReportsAValueKeptInALocal(string body) =>
        Assert.Equal(
            ["APIA7001_AccumulatingMember"],
            new ReportedIds(
                new AccumulatingMemberRule(),
                new SaveSnippet(
                    "post",
                    $$"""public sealed class Counting(IBranch branch) { public async Task Run(Post post) { {{body}} } }"""
                ).Code()
            )
        );

    [Fact]
    public void Rule_ReportsARecordNestedInASavedOne() =>
        Assert.Equal(
            ["APIA7001_AccumulatingMember"],
            new ReportedIds(
                new AccumulatingMemberRule(),
                new SaveSnippet(
                    "post",
                    """
                    public sealed record Stock(int Count);
                    public sealed record Product(Stock Stock);
                    public sealed class Selling(IBranch branch)
                    {
                        public Task Run(Product product) =>
                            branch.Save(product with { Stock = product.Stock with { Count = product.Stock.Count - 1 } });
                    }
                    """
                ).Code()
            )
        );

    [Fact]
    public void Rule_PassesARecordThatNoBranchSaves() =>
        Assert.Empty(
            new ReportedIds(
                new AccumulatingMemberRule(),
                new SaveSnippet(
                    "post",
                    """
                    public sealed record Tally(int Sum);
                    public sealed class Counting { public Tally Next(Tally tally) => tally with { Sum = tally.Sum + 1 }; }
                    """
                ).Code()
            )
        );

    [Fact]
    public void Rule_ReportsTheSaveOfABranchNamedByItsClass() =>
        Assert.Equal(
            ["APIA7001_AccumulatingMember"],
            new ReportedIds(
                new AccumulatingMemberRule(),
                new SaveSnippet(
                    "post",
                    """
                    public sealed record Tally(int Sum);
                    public sealed class StoreBranch : IBranch { public Task Save<T>(T entity) => Task.CompletedTask; }
                    public sealed class Counting(StoreBranch branch)
                    {
                        public Task Run(Tally tally) => branch.Save(tally with { Sum = tally.Sum + 1 });
                    }
                    """
                ).Code()
            )
        );

    [Fact]
    public void Rule_NamesTheEntityAndTheMember() =>
        Assert.StartsWith(
            "'Post.Likes' is made from its own old value",
            new ReportedDiagnostics(
                new AccumulatingMemberRule(),
                new SaveSnippet("post with { Likes = post.Likes + 1 }")
                    .Code()
            ).Single()
                .GetMessage()
        );
}
