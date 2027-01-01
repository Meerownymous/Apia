namespace Apia.Tests.Postgres;

/// <summary>Bundle made of a function.</summary>
public abstract class BundleEnvelope(Func<Task<(string Outcomes, string Writes)>> outcome) : IBundle
{
    public Task<(string Outcomes, string Writes)> Outcome() => outcome();
}
