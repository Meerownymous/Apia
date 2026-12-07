namespace Apia.File;

/// <summary>Where an index says some ids lie, and the generation of the state it names them in.</summary>
public sealed record IndexedPlaces(long Generation, IReadOnlyDictionary<Guid, StoredPlace> Places);
