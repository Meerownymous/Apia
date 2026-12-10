namespace Apia.Memory.Branch;

/// <summary>Branches, each a unit of work of its own.</summary>
public interface IBranches
{
    /// <summary>A new branch.</summary>
    IBranch Branch();
}
