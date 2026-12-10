using Apia.Memory.Blobs;
using Apia.Memory.Branch.Questions;
using Apia.Tests.Entities;
using OneOf;
using Xunit;

namespace Apia.Tests.Identity;

/// <summary>Results that show the same values have one id, and any others have one each.</summary>
public sealed class ShownValuesIdentityTests
{
    [Fact]
    public void Of_IsTheSame_ForCollectionsOfTheSameValues()
    {
        var identity = new ShownValuesIdentity<IReadOnlyList<int>>();
        IReadOnlyList<int> result = [1, 2];
        IReadOnlyList<int> other = [1, 2];

        Assert.Equal(
            identity.Of(result),
            identity.Of(other)
        );
    }

    [Fact]
    public void Of_Differs_WhereASubtypeInACollectionShowsAnotherValue()
    {
        var identity = new ShownValuesIdentity<IReadOnlyList<Picture>>();
        IReadOnlyList<Picture> result =
        [
            new Labelled(1, "sunrise")
        ];
        IReadOnlyList<Picture> other =
        [
            new Labelled(1, "sunset")
        ];

        Assert.NotEqual(
            identity.Of(result),
            identity.Of(other)
        );
    }

    [Fact]
    public void Of_Differs_WhereASubtypeInAMemberShowsAnotherValue()
    {
        var identity = new ShownValuesIdentity<Framed>();
        Framed result = new(
            new Labelled(1, "sunrise")
        );
        Framed other = new(
            new Labelled(1, "sunset")
        );

        Assert.NotEqual(
            identity.Of(result),
            identity.Of(other)
        );
    }

    [Fact]
    public void Of_Differs_WhereTheSameElementsStandUnderOtherKeys()
    {
        var identity = new ShownValuesIdentity<ILookup<int, int>>();
        ILookup<int, int> result = new[] { 1 }
            .ToLookup(_ => 1);
        ILookup<int, int> other = new[] { 1 }
            .ToLookup(_ => 2);

        Assert.NotEqual(
            identity.Of(result),
            identity.Of(other)
        );
    }

    [Fact]
    public void Of_Differs_WhereADictionaryHoldsAnotherValue()
    {
        var identity = new ShownValuesIdentity<IReadOnlyDictionary<string, int>>();
        IReadOnlyDictionary<string, int> result = new Dictionary<string, int> { ["a"] = 1 };
        IReadOnlyDictionary<string, int> other = new Dictionary<string, int> { ["a"] = 2 };

        Assert.NotEqual(
            identity.Of(result),
            identity.Of(other)
        );
    }

    [Fact]
    public void Of_IsTheSame_ForUnionsOfTheSameOutcome()
    {
        var identity = new ShownValuesIdentity<OneOf<int, string>>();
        OneOf<int, string> result = 1;
        OneOf<int, string> other = 1;

        Assert.Equal(
            identity.Of(result),
            identity.Of(other)
        );
    }

    [Fact]
    public void Of_Differs_ForUnionsOfAnotherOutcome()
    {
        var identity = new ShownValuesIdentity<OneOf<int, string>>();
        OneOf<int, string> result = 1;
        OneOf<int, string> other = "1";

        Assert.NotEqual(
            identity.Of(result),
            identity.Of(other)
        );
    }

    [Fact]
    public void Of_IsTheSame_ForTuplesOfTheSameValues()
    {
        var identity = new ShownValuesIdentity<(int, string)>();
        (int, string) result = (1, "a");
        (int, string) other = (1, "a");

        Assert.Equal(
            identity.Of(result),
            identity.Of(other)
        );
    }

    [Fact]
    public void Of_Differs_ForTuplesOfOtherValues()
    {
        var identity = new ShownValuesIdentity<(int, string)>();
        (int, string) result = (1, "a");
        (int, string) other = (1, "b");

        Assert.NotEqual(
            identity.Of(result),
            identity.Of(other)
        );
    }

    [Fact]
    public void Of_Differs_EachTime_ForAResultThatShowsNoValue()
    {
        var identity = new ShownValuesIdentity<AsBlob<Poster>>();
        var blob = new AsBlob<Poster>(
            new Poster(Guid.NewGuid(), "Night"),
            new GivenContent(new MemoryStream())
        );

        Assert.NotEqual(
            identity.Of(blob),
            identity.Of(blob)
        );
    }

    [Fact]
    public void Of_Differs_EachTime_ForAResultThatNamesAType()
    {
        var identity = new ShownValuesIdentity<None>();
        var none = new None(typeof(Post));

        Assert.NotEqual(
            identity.Of(none),
            identity.Of(none)
        );
    }

    /// <summary>A picture, left to its subtypes.</summary>
    private abstract record Picture(int Number);

    /// <summary>A picture with a label.</summary>
    private sealed record Labelled(int Number, string Label) : Picture(Number);

    /// <summary>A picture in a frame.</summary>
    private sealed record Framed(Picture Picture);
}
