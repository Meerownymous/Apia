namespace Apia;

/// <summary>What a branch staged for one entity type, before any store is named.</summary>
public interface IStagedEntries
{
    /// <summary>
    /// These entries as changes over the given stores. The stores are named here rather than when the
    /// entries were first staged, so that a commit can compare and write against stores of its own —
    /// a backend whose one step needs a transaction opens it at the commit and hands those stores in.
    /// </summary>
    IStagedChanges Changes(IStores stores);
}
