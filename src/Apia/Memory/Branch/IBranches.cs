namespace Apia.Memory.Branch;

/// <summary>
/// Where writing into a memory starts: the units of work it hands out. The whole of what a use case
/// that writes is given, so it reads through its branch and nowhere else — see
/// docs/adr/0007-writing-has-its-own-entry.md.
/// </summary>
public interface IBranches
{
    /// <summary>A new unit of work, expected to serve one piece of work and commit once.</summary>
    IBranch Branch();
}
