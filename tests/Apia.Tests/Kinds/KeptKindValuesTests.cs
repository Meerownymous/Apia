using Apia.Kinds;
using Xunit;

namespace Apia.Tests.Kinds;

/// <summary>Tests of values for many kinds, each made on its first use and then kept.</summary>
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
    public void KeptValue_KeepsNothing_ForAKindNotMadeYet()
    {
        var values = new KeptKindValues();
        values.KeptValue<string>();

        Assert.Equal(
            "made",
            values.Value("made", static text => text)
        );
    }

    [Fact]
    public void KeptValue_AnswersTheValue_ForAKindMadeBefore()
    {
        var values = new KeptKindValues();
        values.Value("made", static text => text);

        Assert.Equal(
            "made",
            values.KeptValue<string>()
                .Match(kept => kept, _ => string.Empty)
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
        // One lambda serves both, for .NET makes its delegate on the first use, which would count.
        Func<Uri, Uri> kept = static uri => uri;
        new KeptKindValues()
            .Value(uri, kept);
        var before = GC.GetAllocatedBytesForCurrentThread();
        new KeptKindValues()
            .Value(uri, kept);

        Assert.InRange(GC.GetAllocatedBytesForCurrentThread() - before, 0, 128);
    }

    [Fact]
    public async Task Value_AnswersEveryAskerOneValueOfEachKind_WhereAsksRace()
    {
        var keptCounts = new List<int>();
        foreach (var round in Enumerable.Range(0, 20))
        {
            var asks = new KindAsks<Uri>(new KeptKindValues(), 32)
                .ToArray();
            var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            // Each caller waits in a thread of its own, so all of them start when the gate opens.
            var racers = Enumerable.Range(0, 8)
                .Select(_ =>
                    Task.Factory.StartNew(
                        () =>
                        {
                            gate.Task.Wait();
                            return asks.Select(ask => ask())
                                .ToArray();
                        },
                        TaskCreationOptions.LongRunning
                    )
                ).ToArray();
            gate.SetResult();
            var answers = await Task.WhenAll(racers);
            // The values are read once more after the race, so a value that was lost in it shows up.
            keptCounts.AddRange(
                asks.Select((ask, kind) =>
                    answers.Select(answer => answer[kind])
                        .Append(ask())
                        .Distinct(ReferenceEqualityComparer.Instance)
                        .Count()
                )
            );
        }

        Assert.Equal([1], keptCounts.Distinct());
    }
}
