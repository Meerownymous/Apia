using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Xunit;

namespace Apia.Modelling.Tests;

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
    public void Rule_ReportsANumberMadeFromItsOldValue(string changed) =>
        Assert.Single(
            Warnings(changed)
        );

    [Theory]
    [InlineData("post with { LikedBy = post.LikedBy.Append(title).ToArray() }")]
    [InlineData("post with { LikedBy = [..post.LikedBy, title] }")]
    [InlineData("post with { LikedBy = post.LikedBy.Where(name => name != title).ToList() }")]
    [InlineData("post with { LikedBy = new List<string>(post.LikedBy) { title } }")]
    [InlineData("post with { Votes = post.Votes.SetItem(title, post.Votes[title] + 1) }")]
    public void Rule_ReportsACollectionMadeFromItsOldValue(string changed) =>
        Assert.Single(
            Warnings(changed)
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
    [InlineData("post with { LikedBy = post.LikedBy }")]
    [InlineData("post with { LikedBy = new[] { title } }")]
    [InlineData("post with { Likes = new Post().Likes + 1 }")]
    public void Rule_PassesAMemberMadeOfNewValues(string changed) =>
        Assert.Empty(
            Warnings(changed)
        );

    [Fact]
    public void Rule_PassesARecordThatNoBranchSaves() =>
        Assert.Empty(
            Warnings(
                "post",
                "public sealed record Tally(int Sum); public sealed class Sums { public Tally Next(Tally tally) => tally with { Sum = tally.Sum + 1 }; }"
            )
        );

    [Fact]
    public void Rule_ReportsAnEntityChangedApartFromItsSave() =>
        Assert.Single(
            Warnings(
                "Liked(post)",
                "public sealed partial class Liking { private static Post Liked(Post post) => post with { Likes = post.Likes + 1 }; }"
            )
        );

    [Fact]
    public void Rule_ReportsTheSaveOfABranchNamedByItsClass() =>
        Assert.Single(
            Warnings(
                "post",
                "public sealed class Rating(StoreBranch branch) { public Task Run(Rated rated) => branch.Save(rated with { Sum = rated.Sum + 1 }); } public sealed record Rated(int Sum);"
            )
        );

    [Fact]
    public void Rule_NamesTheMemberAndTheWayOut() =>
        Assert.StartsWith(
            "'Post.Likes' is made from its own old value",
            Warnings("post with { Likes = post.Likes + 1 }")
                .Single()
                .GetMessage()
        );

    /// <summary>The diagnostics of a use case that saves the changed post, errors of the compiler among them.</summary>
    private static ImmutableArray<Diagnostic> Warnings(string changed, string further = "") =>
        CSharpCompilation.Create(
            "Snippet",
            [
                CSharpSyntaxTree.ParseText(
                    $$"""
                    using System;
                    using System.Collections.Generic;
                    using System.Collections.Immutable;
                    using System.Linq;
                    using System.Threading.Tasks;
                    using Apia.Memory.Branch;

                    public sealed record Post(
                        Guid PostId = default,
                        string Title = "",
                        int Likes = 0,
                        decimal? Rating = null,
                        bool Hidden = false,
                        DateTime Due = default
                    )
                    {
                        public IReadOnlyList<string> LikedBy { get; init; } = [];
                        public ImmutableDictionary<string, int> Votes { get; init; } = ImmutableDictionary<string, int>.Empty;
                    }

                    public sealed partial class Liking(IBranch branch)
                    {
                        public Task Run(Post post, string title) => branch.Save({{changed}});
                    }

                    {{further}}
                    """
                )
            ],
            ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
                .Split(Path.PathSeparator)
                .Select(path => MetadataReference.CreateFromFile(path)),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
        ).WithAnalyzers([new AccumulatingMemberRule()])
            .GetAllDiagnosticsAsync()
            .GetAwaiter()
            .GetResult()
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error || diagnostic.Id == "APIA7001")
            .ToImmutableArray();
}
