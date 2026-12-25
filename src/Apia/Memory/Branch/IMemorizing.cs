namespace Apia.Memory.Branch;

/// <summary>Side of a memory that takes changes, each branch a unit of work.</summary>
public interface IMemorizing
{
    /// <summary>New branch.</summary>
    IBranch NewBranch();
}
