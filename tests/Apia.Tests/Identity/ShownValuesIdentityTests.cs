using System.Collections.Specialized;
using System.Net.Mail;
using System.Numerics;
using System.Text;
using System.Xml;
using Apia.Memory.Blobs;
using Apia.Memory.Branch.Questions;
using Apia.Tests.Entities;
using OneOf;
using Xunit;

namespace Apia.Tests.Identity;

/// <summary>Tests that results which show the same values get the same id, and all others different ones.</summary>
public sealed class ShownValuesIdentityTests
{
    [Fact]
    public void Of_IsTheSame_ForCollectionsOfTheSameValues()
    {
        var identity = new ShownValuesIdentity<IReadOnlyList<int>>();
        IReadOnlyList<int> result = [1, 2];
        IReadOnlyList<int> otherValue = [1, 2];

        Assert.Equal(
            identity.Of(result),
            identity.Of(otherValue)
        );
    }

    [Fact]
    public void Of_Differs_WhereAnHeirInACollectionShowsAnotherValue()
    {
        var identity = new ShownValuesIdentity<IReadOnlyList<Picture>>();
        IReadOnlyList<Picture> result =
        [
            new LabelledPicture(1, "sunrise")
        ];
        IReadOnlyList<Picture> otherValue =
        [
            new LabelledPicture(1, "sunset")
        ];

        Assert.NotEqual(
            identity.Of(result),
            identity.Of(otherValue)
        );
    }

    [Fact]
    public void Of_Differs_WhereAnHeirInAMemberShowsAnotherValue()
    {
        var identity = new ShownValuesIdentity<FramedPicture>();

        Assert.NotEqual(
            identity.Of(
                new FramedPicture(
                    new LabelledPicture(1, "sunrise")
                )
            ),
            identity.Of(
                new FramedPicture(
                    new LabelledPicture(1, "sunset")
                )
            )
        );
    }

    [Fact]
    public void Of_Differs_WhereTheSameElementsStandUnderOtherKeys()
    {
        var identity = new ShownValuesIdentity<ILookup<int, int>>();

        Assert.NotEqual(
            identity.Of(
                new[] { 1 }
                    .ToLookup(_ => 1)
            ),
            identity.Of(
                new[] { 1 }
                    .ToLookup(_ => 2)
            )
        );
    }

    [Fact]
    public void Of_Differs_WhereADictionaryHoldsAnotherValue()
    {
        var identity = new ShownValuesIdentity<IReadOnlyDictionary<string, int>>();
        IReadOnlyDictionary<string, int> result = new Dictionary<string, int> { ["a"] = 1 };
        IReadOnlyDictionary<string, int> otherValue = new Dictionary<string, int> { ["a"] = 2 };

        Assert.NotEqual(
            identity.Of(result),
            identity.Of(otherValue)
        );
    }

    [Fact]
    public void Of_IsTheSame_ForUnionsOfTheSameOutcome()
    {
        var identity = new ShownValuesIdentity<OneOf<int, string>>();
        OneOf<int, string> result = 1;
        OneOf<int, string> otherValue = 1;

        Assert.Equal(
            identity.Of(result),
            identity.Of(otherValue)
        );
    }

    [Fact]
    public void Of_Differs_ForUnionsOfAnotherOutcome()
    {
        var identity = new ShownValuesIdentity<OneOf<int, string>>();
        OneOf<int, string> result = 1;
        OneOf<int, string> otherValue = "1";

        Assert.NotEqual(
            identity.Of(result),
            identity.Of(otherValue)
        );
    }

    [Fact]
    public void Of_IsTheSame_ForTuplesOfTheSameValues()
    {
        var identity = new ShownValuesIdentity<(int, string)>();

        Assert.Equal(
            identity.Of((1, "a")),
            identity.Of((1, "a"))
        );
    }

    [Fact]
    public void Of_Differs_ForTuplesOfOtherValues()
    {
        var identity = new ShownValuesIdentity<(int, string)>();

        Assert.NotEqual(
            identity.Of((1, "a")),
            identity.Of((1, "b"))
        );
    }

    [Fact]
    public void Of_Differs_EachTime_ForAResultThatShowsNoValue()
    {
        var identity = new ShownValuesIdentity<IBlob<Poster>>();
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
    public void Of_Differs_EachTime_ForAResultThatNamesAClass()
    {
        var identity = new ShownValuesIdentity<None>();
        var none = new None(typeof(Post));

        Assert.NotEqual(
            identity.Of(none),
            identity.Of(none)
        );
    }

    [Fact]
    public void Of_Differs_WhereAnIgnoredMemberHoldsAnotherValue()
    {
        var identity = new ShownValuesIdentity<RatedPicture>();

        Assert.NotEqual(
            identity.Of(
                new RatedPicture(1, 4)
            ),
            identity.Of(
                new RatedPicture(1, 5)
            )
        );
    }

    [Fact]
    public void Of_IsTheSame_WhereAnIgnoredMemberHoldsTheSameValue()
    {
        var identity = new ShownValuesIdentity<RatedPicture>();

        Assert.Equal(
            identity.Of(
                new RatedPicture(1, 4)
            ),
            identity.Of(
                new RatedPicture(1, 4)
            )
        );
    }

    [Fact]
    public void Of_Differs_WhereAnIgnoredCollectionHoldsAnotherValue()
    {
        var identity = new ShownValuesIdentity<RatedPictures>();

        Assert.NotEqual(
            identity.Of(
                new RatedPictures([1], [4])
            ),
            identity.Of(
                new RatedPictures([1], [5])
            )
        );
    }

    [Fact]
    public void Of_IsTheSame_WhereAnIgnoredCollectionHoldsTheSameValues()
    {
        var identity = new ShownValuesIdentity<RatedPictures>();

        Assert.Equal(
            identity.Of(
                new RatedPictures([1], [4])
            ),
            identity.Of(
                new RatedPictures([1], [4])
            )
        );
    }

    [Fact]
    public void Of_Differs_WhereAConverterLeavesTheChangeOut()
    {
        var identity = new ShownValuesIdentity<WeighedPicture>();

        Assert.NotEqual(
            identity.Of(
                new WeighedPicture(1, new Weight(1200))
            ),
            identity.Of(
                new WeighedPicture(1, new Weight(1300))
            )
        );
    }

    [Fact]
    public void Of_Differs_WhereTheConverterOfAMemberLeavesTheChangeOut()
    {
        var identity = new ShownValuesIdentity<RoundedPicture>();

        Assert.NotEqual(
            identity.Of(
                new RoundedPicture(1, 610)
            ),
            identity.Of(
                new RoundedPicture(1, 620)
            )
        );
    }

    [Fact]
    public void Of_IsTheSame_WhereAMemberWithAConverterHoldsTheSameValue()
    {
        var identity = new ShownValuesIdentity<RoundedPicture>();

        Assert.Equal(
            identity.Of(
                new RoundedPicture(1, 610)
            ),
            identity.Of(
                new RoundedPicture(1, 610)
            )
        );
    }

    [Fact]
    public void Of_Differs_WhereAPrivateFieldHoldsAnotherValue()
    {
        var identity = new ShownValuesIdentity<ViewedPicture>();

        Assert.NotEqual(
            identity.Of(
                new ViewedPicture(1, 0)
            ),
            identity.Of(
                new ViewedPicture(1, 7)
            )
        );
    }

    [Fact]
    public void Of_Differs_WhereACollectionKeepsAnotherValueBesideItsElements()
    {
        var identity = new ShownValuesIdentity<IEnumerable<int>>();

        Assert.NotEqual(
            identity.Of(
                new PictureNumbers([1], 2)
            ),
            identity.Of(
                new PictureNumbers([1], 3)
            )
        );
    }

    [Fact]
    public void Of_Differs_EachTime_ForAResultThatLeadsBackToItself()
    {
        var identity = new ShownValuesIdentity<LinkedPicture>();
        var links = new List<Picture>();
        var picture = new LinkedPicture(1, links);
        links.Add(picture);

        Assert.NotEqual(
            identity.Of(picture),
            identity.Of(picture)
        );
    }

    [Fact]
    public void Of_IsTheSame_WhereResultsAreEqualByAnEqualityOfTheirOwn()
    {
        var identity = new ShownValuesIdentity<CaselessTitle>();

        Assert.Equal(
            identity.Of(
                new CaselessTitle("Dawn")
            ),
            identity.Of(
                new CaselessTitle("DAWN")
            )
        );
    }

    [Fact]
    public void Of_Differs_WhereResultsAreUnequalByAnEqualityOfTheirOwn()
    {
        var identity = new ShownValuesIdentity<CaselessTitle>();

        Assert.NotEqual(
            identity.Of(
                new CaselessTitle("Dawn")
            ),
            identity.Of(
                new CaselessTitle("Dusk")
            )
        );
    }

    [Fact]
    public void Of_IsTheSame_WhereTheElementsAreEqualByAnEqualityOfTheirOwn()
    {
        var identity = new ShownValuesIdentity<IReadOnlyList<CaselessTitle>>();

        Assert.Equal(
            identity.Of(
                [new CaselessTitle("Dawn")]
            ),
            identity.Of(
                [new CaselessTitle("DAWN")]
            )
        );
    }

    [Fact]
    public void Of_Differs_WhereAnInheritedEqualityLeavesTheChangeOut()
    {
        var identity = new ShownValuesIdentity<CaselessTitle>();

        Assert.NotEqual(
            identity.Of(
                new NumberedTitle("Dawn", 1)
            ),
            identity.Of(
                new NumberedTitle("Dawn", 2)
            )
        );
    }

    [Fact]
    public void Of_Differs_WhereAnotherClassHoldsTheSameValues()
    {
        var identity = new ShownValuesIdentity<Picture>();

        Assert.NotEqual(
            identity.Of(
                new DrawnPicture(1)
            ),
            identity.Of(
                new PaintedPicture(1)
            )
        );
    }

    [Fact]
    public void Of_Differs_WhereTheConverterOfAnOptionalMemberLeavesTheChangeOut()
    {
        var identity = new ShownValuesIdentity<MeasuredPicture>();

        Assert.NotEqual(
            identity.Of(
                new MeasuredPicture(1, new Length(120))
            ),
            identity.Of(
                new MeasuredPicture(1, new Length(130))
            )
        );
    }

    [Fact]
    public void Of_Differs_WhereAUnionKeepsAnotherValueBesideItsOutcome()
    {
        var identity = new ShownValuesIdentity<IOneOf>();

        Assert.NotEqual(
            identity.Of(
                new NumberOrTitle(1, 2)
            ),
            identity.Of(
                new NumberOrTitle(1, 3)
            )
        );
    }

    [Fact]
    public void Of_Differs_ForAnotherBigNumber()
    {
        var identity = new ShownValuesIdentity<BigInteger>();

        Assert.NotEqual(
            identity.Of(
                new BigInteger(3)
            ),
            identity.Of(
                new BigInteger(5)
            )
        );
    }

    [Fact]
    public void Of_IsTheSame_ForTheSameBigNumber()
    {
        var identity = new ShownValuesIdentity<BigInteger>();

        Assert.Equal(
            identity.Of(
                new BigInteger(3)
            ),
            identity.Of(
                new BigInteger(3)
            )
        );
    }

    [Fact]
    public void Of_Differs_WhereAClassOfTheSdkHidesTheChange()
    {
        var identity = new ShownValuesIdentity<StringBuilder>();

        Assert.NotEqual(
            identity.Of(
                new StringBuilder("Dawn")
            ),
            identity.Of(
                new StringBuilder("Dusk")
            )
        );
    }

    [Fact]
    public void Of_Differs_WhereANamedValueChanged()
    {
        var identity = new ShownValuesIdentity<NameValueCollection>();

        Assert.NotEqual(
            identity.Of(
                new NameValueCollection { { "title", "Dawn" } }
            ),
            identity.Of(
                new NameValueCollection { { "title", "Dusk" } }
            )
        );
    }

    [Fact]
    public void Of_IsTheSame_ForTuplesOfEqualLists()
    {
        var identity = new ShownValuesIdentity<Tuple<int, IReadOnlyList<int>>>();

        Assert.Equal(
            identity.Of(
                new Tuple<int, IReadOnlyList<int>>(1, [2])
            ),
            identity.Of(
                new Tuple<int, IReadOnlyList<int>>(1, [2])
            )
        );
    }

    [Fact]
    public void Of_Differs_WhereAnHeirDefinesAnEqualityThatTellsTheChange()
    {
        var identity = new ShownValuesIdentity<IReadOnlyList<CaselessTitle>>();

        Assert.NotEqual(
            identity.Of(
                [new CaselessTitle("Dawn"), new DatedTitle("Dawn", 1)]
            ),
            identity.Of(
                [new CaselessTitle("Dawn"), new DatedTitle("Dawn", 2)]
            )
        );
    }

    [Fact]
    public void Of_Differs_WhereAnAttributeOfXmlChanged()
    {
        var identity = new ShownValuesIdentity<XmlNode>();

        Assert.NotEqual(
            identity.Of(
                new XmlDocument { InnerXml = "<title year='1'/>" }
            ),
            identity.Of(
                new XmlDocument { InnerXml = "<title year='2'/>" }
            )
        );
    }

    [Fact]
    public void Of_Differs_WhereABaseClassOfTheSdkHidesTheChange()
    {
        var identity = new ShownValuesIdentity<HttpContent>();

        Assert.NotEqual(
            identity.Of(
                new TitleContent("Dawn")
            ),
            identity.Of(
                new TitleContent("Dusk")
            )
        );
    }

    [Fact]
    public void Of_Differs_WhereAnotherCollectionHoldsTheSameElements()
    {
        var identity = new ShownValuesIdentity<IReadOnlyList<int>>();

        Assert.NotEqual(
            identity.Of(
                new FramedNumbers([1])
            ),
            identity.Of(
                new SoldNumbers([1])
            )
        );
    }

    [Fact]
    public void Of_IsTheSame_WhereARequiredIgnoredMemberHoldsTheSameValue()
    {
        var identity = new ShownValuesIdentity<GradedPicture>();

        Assert.Equal(
            identity.Of(
                new GradedPicture(1) { Grade = 2 }
            ),
            identity.Of(
                new GradedPicture(1) { Grade = 2 }
            )
        );
    }

    [Fact]
    public void Of_Differs_WhereAnEqualityOfTheSdkLeavesTheChangeOut()
    {
        var identity = new ShownValuesIdentity<MailAddress>();

        Assert.NotEqual(
            identity.Of(
                new LabelledAddress("ada@example.com", "home")
            ),
            identity.Of(
                new LabelledAddress("ada@example.com", "work")
            )
        );
    }
}
