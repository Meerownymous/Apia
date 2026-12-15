using Apia.Rules.Names;
using Xunit;

namespace Apia.Rules.Tests.Names;

public sealed class OneSentenceCommentRuleTests
{
    [Theory]
    [InlineData("/// <summary>A plan. It holds steps.</summary>")]
    [InlineData("/// <summary>The given plan with the given steps.</summary>")]
    [InlineData(
        "/// <summary>A plan one two three four five six seven eight nine ten eleven twelve thirteen fourteen fifteen sixteen seventeen eighteen nineteen twenty twentyone twentytwo twentythree twentyfour.</summary>"
    )]
    [InlineData("/// <summary>A plan.</summary>\n/// <remarks>It holds steps. It throws.</remarks>")]
    public void Rule_ReportsADocCommentBeyondOneShortSentence(string comment) =>
        Assert.Contains(
            "APIA4008",
            new ReportedIds(new OneSentenceCommentRule(), $"{comment}\npublic class Plan {{ }}")
        );

    [Theory]
    [InlineData("/// <summary>A plan of steps.</summary>")]
    [InlineData("/// <summary>The given plan, or <see cref=\"Plan\"/> where it has no steps.</summary>")]
    [InlineData("/// <summary>Tells of a text: <c>post.Content.IsStorable()</c>.</summary>")]
    [InlineData("// A plan. It holds steps.")]
    public void Rule_PassesADocCommentOfOneShortSentence(string comment) =>
        Assert.Empty(
            new ReportedIds(new OneSentenceCommentRule(), $"{comment}\npublic class Plan {{ }}")
        );
}
