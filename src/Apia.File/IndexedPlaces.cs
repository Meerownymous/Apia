namespace Apia.File;

/// <summary>The places of some ids in an index, and the generation of its state.</summary>
public sealed record IndexedPlaces(long Generation, IReadOnlyDictionary<Guid, StoredPlace> Places);
