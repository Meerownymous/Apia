namespace Apia.Tests.Postgres;

/// <summary>Several commits that wait at the same time and may be written together.</summary>
public interface IBundle
{
    /// <summary>Outcome of each member, and the different sizes of the writes, smallest first.</summary>
    Task<(string Outcomes, string Writes)> Outcome();
}
