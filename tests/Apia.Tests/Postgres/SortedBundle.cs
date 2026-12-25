namespace Apia.Tests.Postgres;

/// <summary>The given bundle, with its outcomes sorted by name.</summary>
public sealed class SortedBundle(IBundle inner) : IBundle
{
    public async Task<(string Outcomes, string Writes)> Outcome()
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
    }
}
