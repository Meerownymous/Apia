namespace Apia.Tests.Postgres;

/// <summary>Bundle with its outcomes sorted by name.</summary>
public sealed class SortedBundle(IBundle inner)
    : BundleEnvelope(async () =>
    {
        var (outcomes, writes) = await inner.Outcome();
        return (
            string.Join(
                ' ',
                outcomes.Split(' ')
                    .Order()
            ),
            writes
        );
    });
