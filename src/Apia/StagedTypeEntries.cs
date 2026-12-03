namespace Apia;

/// <summary>What a branch staged for entities of type T, waiting for the stores to compare and write against.</summary>
public sealed class StagedTypeEntries<T>(Staged<T> staged, IIdentity<T> identity) : IStagedEntries where T : notnull
{
    public IStagedChanges Changes(IStores stores) => new StagedChanges<T>(stores.Store<T>(), staged, identity);
}
