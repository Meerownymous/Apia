using System.Diagnostics;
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

    [Fact]
    public void Value_FindsTheLastOfSixtyFourKinds_AboutAsFastAsTheFirst()
    {
        var values = new KeptKindValues();
        // Each ask names a kind of its own: a list of the kind before, so the sixty-four differ.
        static IReadOnlyList<Func<object>> Asks<TKind>(KeptKindValues values, int kinds) =>
            kinds == 0
                ? []
                :
                [
                    () => values.Value(values, static _ => new List<TKind>()),
                    .. Asks<List<TKind>>(values, kinds - 1)
                ];
        var asks = Asks<Uri>(values, 64);
        foreach (var ask in asks)
            ask();
        var firstTicks = long.MaxValue;
        var lastTicks = long.MaxValue;
        // The fastest of many rounds, so that a pause of the machine counts for neither kind.
        for (var round = 0; round < 1000; round++)
        {
            var started = Stopwatch.GetTimestamp();
            for (var ask = 0; ask < 1000; ask++)
                asks[0]();
            var between = Stopwatch.GetTimestamp();
            for (var ask = 0; ask < 1000; ask++)
                asks[^1]();
            firstTicks = Math.Min(firstTicks, between - started);
            lastTicks = Math.Min(lastTicks, Stopwatch.GetTimestamp() - between);
        }

        Assert.InRange(lastTicks, 0, 3 * firstTicks);
    }
}
