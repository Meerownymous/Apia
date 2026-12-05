namespace Apia.Memory.Branch;

/// <summary>Where writing into a memory starts, and the whole of what a writing use case is given.</summary>
public interface IBranches
{
    /// <summary>A new unit of work, serving one piece of work and committing once.</summary>
    IBranch Branch();
}
