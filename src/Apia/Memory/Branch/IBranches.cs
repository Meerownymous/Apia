namespace Apia.Memory.Branch;

/// <summary>
/// Where writing starts, and the whole of what a writing use case is given; each <c>Branch()</c> is a new unit
/// of work.
/// </summary>
public interface IBranches
{
    /// <summary>A new unit of work for one piece of work, committing once.</summary>
    IBranch Branch();
}
