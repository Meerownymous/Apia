using Apia.Kinds;
using Xunit;

namespace Apia.Tests.Kinds;

/// <summary>Values of many kinds, each made on first ask and kept under its own kind.</summary>
public sealed class KeptKindValuesTests
{
    [Fact]
    public void Value_MakesTheValueOnce_ForAKindAskedAgain()
    {
        var madeValues = new List<Uri>();
        var values = new KeptKindValues();
        values.Value(
            madeValues,
            static made =>
            {
                made.Add(
                    new Uri("https://apia.example/")
                );
                return made[^1];
            }
        );
        values.Value(
            madeValues,
            static made =>
            {
                made.Add(
                    new Uri("https://apia.example/")
                );
                return made[^1];
            }
        );

        Assert.Single(madeValues);
    }

    [Fact]
    public void Value_AnswersTheFirstValue_ForAKindAskedAgain()
    {
        var values = new KeptKindValues();
        values.Value("first", static text => new Uri($"https://apia.example/{text}"));

        Assert.Equal(
            new Uri("https://apia.example/first"),
            values.Value("second", static text => new Uri($"https://apia.example/{text}"))
        );
    }

    [Fact]
    public void Value_TellsKindsApart()
    {
        var values = new KeptKindValues();
        values.Value("uri", static text => new Uri($"https://apia.example/{text}"));

        Assert.Equal(
            "text",
            values.Value("text", static text => text)
        );
    }

    [Fact]
    public void Value_KeepsAFirstKind_InFewerBytesThanAConcurrentDictionaryTakes()
    {
        var uri = new Uri("https://apia.example/");
        // One lambda for both, for the first ask of a lambda makes its delegate.
        Func<Uri, Uri> kept = static uri => uri;
        new KeptKindValues()
            .Value(uri, kept);
        var before = GC.GetAllocatedBytesForCurrentThread();
        new KeptKindValues()
            .Value(uri, kept);

        Assert.InRange(GC.GetAllocatedBytesForCurrentThread() - before, 0, 128);
    }
}
