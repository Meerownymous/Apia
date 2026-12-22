namespace Apia.Tests.Postgres;

/// <summary>Commits that wait at the same time for a lead that writes them.</summary>
public interface IBundle
{
    /// <summary>What came of each member, and the sizes the writes came in, each once and smallest first.</summary>
    Task<(string Outcomes, string Writes)> Outcome();
}
