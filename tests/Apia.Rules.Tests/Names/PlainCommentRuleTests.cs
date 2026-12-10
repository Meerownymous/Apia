using Apia.Rules.Names;
using Xunit;

namespace Apia.Rules.Tests.Names;

public sealed class PlainCommentRuleTests
{
    [Theory]
    [InlineData("/// <summary>A blueprint of one entity type.</summary>")]
    [InlineData("/// <summary>The entities of type T.</summary>")]
    [InlineData("/// <summary>Types, each with its id.</summary>")]
    public void Rule_ReportsADocCommentThatSpeaksOfAType(string comment) =>
        Assert.Contains(
            "APIA4003",
            new ReportedIds(new PlainCommentRule(), $"{comment}\npublic class Plan {{ }}")
        );

    [Theory]
    [InlineData("/// <summary>A blueprint of one entity.</summary>")]
    [InlineData("/// <summary>The media type of the picture.</summary>")]
    [InlineData("/// <summary>What is typed into the field.</summary>")]
    [InlineData("// The compiler infers the type.")]
    public void Rule_PassesADocCommentThatSpeaksOfTheThing(string comment) =>
        Assert.Empty(
            new ReportedIds(new PlainCommentRule(), $"{comment}\npublic class Plan {{ }}")
        );
}
