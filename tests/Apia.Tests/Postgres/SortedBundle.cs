namespace Apia.Tests.Postgres;

/// <summary>The given bundle, its outcomes in the order of their names, whichever member came first.</summary>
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
