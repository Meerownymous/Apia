using Apia.Sources;
using Xunit;

namespace Apia.Tests.Sources;

public sealed class StickyObjectSourceTests
{
    [Fact]
    public void Object_MakesTheObjectOnce_ForAClassAskedAgain()
    {
        var madeObjects = new List<Uri>();
        var source = new StickyObjectSource();
        source.Object(
            madeObjects,
            static made =>
            {
                made.Add(new Uri("https://apia.example/"));
                return made[^1];
            }
        );
        source.Object(
            madeObjects,
            static made =>
            {
                made.Add(new Uri("https://apia.example/"));
                return made[^1];
            }
        );

        Assert.Single(madeObjects);
    }

    [Fact]
    public void Object_AnswersTheFirstObject_ForAClassAskedAgain()
    {
        var source = new StickyObjectSource();
        source.Object("first", static text => new Uri($"https://apia.example/{text}"));

        Assert.Equal(
            new Uri("https://apia.example/first"),
            source.Object("second", static text => new Uri($"https://apia.example/{text}"))
        );
    }

    [Fact]
    public void Object_KeepsNothing_ForAClassNotMadeYet()
    {
        var source = new StickyObjectSource();
        source.Object<string>();

        Assert.Equal(
            "made",
            source.Object("made", static text => text)
        );
    }

    [Fact]
    public void Object_AnswersTheObject_ForAClassMadeBefore()
    {
        var source = new StickyObjectSource();
        source.Object("made", static text => text);

        Assert.Equal(
            "made",
            source.Object<string>()
                .Match(kept => kept, _ => string.Empty)
        );
    }

    [Fact]
    public void Object_TellsClassesApart()
    {
        var source = new StickyObjectSource();
        source.Object("uri", static text => new Uri($"https://apia.example/{text}"));

        Assert.Equal(
            "text",
            source.Object("text", static text => text)
        );
    }

    [Fact]
    public void Object_KeepsAFirstObject_InFewerBytesThanAConcurrentDictionaryTakes()
    {
        var uri = new Uri("https://apia.example/");
        // One lambda serves both, for .NET makes its delegate on the first use, which would count.
        Func<Uri, Uri> kept = static uri => uri;
        new StickyObjectSource()
            .Object(uri, kept);
        var before = GC.GetAllocatedBytesForCurrentThread();
        new StickyObjectSource()
            .Object(uri, kept);

        Assert.InRange(GC.GetAllocatedBytesForCurrentThread() - before, 0, 128);
    }

    [Fact]
    public async Task Object_AnswersEveryAskerOneObjectOfEachClass_WhereAsksRace()
    {
        var keptCounts = new List<int>();
        foreach (var round in Enumerable.Range(0, 20))
        {
            var asks = new ObjectAsks<Uri>(new StickyObjectSource(), 32)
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
            // The objects are read once more after the race, so an object that was lost in it shows up.
            keptCounts.AddRange(
                asks.Select((ask, place) =>
                    answers.Select(answer => answer[place])
                        .Append(ask())
                        .Distinct(ReferenceEqualityComparer.Instance)
                        .Count()
                )
            );
        }

        Assert.Equal([1], keptCounts.Distinct());
    }
}
