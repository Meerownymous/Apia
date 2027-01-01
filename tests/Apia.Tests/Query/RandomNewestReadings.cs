using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Test.Shared;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>Answers for random readings that lie ticks apart, in two branches that changed some and after each commit.</summary>
// The same seed makes the same readings and asks the same starts.
public sealed class RandomNewestReadings(int seed, IMemory memory) : IAsyncEnumerable<Reading>
{
    private const int TICKS = 30;

    public async IAsyncEnumerator<Reading> GetAsyncEnumerator(CancellationToken cancellationToken = default)
    {
        var random = new Random(seed);
        var sensors = Enumerable.Range(0, 3)
            .Select(_ => RandomId(random))
            .ToArray();
        var readings = Enumerable.Range(0, 24)
            .Select(_ => RandomReading(random, sensors))
            .ToArray();
        await AssertMemory.Commits(() => memory.Commit(branch => SaveAll(branch, readings)));
        foreach (var _ in Enumerable.Range(0, 2))
        {
            var branch = memory.NewBranch();
            random.Shuffle(readings);
            await SaveAll(
                branch,
                readings.Take(6)
                    .Select(reading => RandomReading(random, sensors) with { ReadingId = reading.ReadingId })
            );
            await SaveAll(
                branch,
                Enumerable.Range(0, 2)
                    .Select(_ => RandomReading(random, sensors))
            );
            foreach (var reading in readings[6..10])
                await branch.Delete<Reading>(reading.ReadingId);
            foreach (var start in
                Enumerable.Range(0, 12)
                    .Select(_ => RandomMoment(random))
                    .Append(DateTimeOffset.MaxValue)
            )
                await foreach (var reading in branch.Aggregate(new NewestReadingsQuery(start, sensors)))
                    yield return reading;
            await AssertBranch.Commits(() => branch.Commit());
            await foreach (
                var reading in
                    memory.Aggregate(
                        new NewestReadingsQuery(
                            RandomMoment(random),
                            sensors
                        )
                    )
            )
                yield return reading;
        }
    }

    private static async Task SaveAll(IBranch branch, IEnumerable<Reading> readings)
    {
        foreach (var reading in readings)
            await branch.Save(reading);
    }

    private static Reading RandomReading(Random random, Guid[] sensors) =>
        new(
            RandomId(random),
            random.GetItems(sensors, 1)[0],
            RandomMoment(random)
        );

    private static DateTimeOffset RandomMoment(Random random) =>
        DateTimeOffset.UnixEpoch.AddTicks(random.Next(-TICKS, TICKS));

    private static Guid RandomId(Random random)
    {
        var bytes = new byte[16];
        random.NextBytes(bytes);
        return new Guid(bytes);
    }
}
