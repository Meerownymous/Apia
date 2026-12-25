namespace Apia.File;

/// <summary>Places of some ids in an index, with the generation of its state.</summary>
public sealed record IndexedPlaces(long Generation, IReadOnlyDictionary<Guid, StoredPlace> Places);
