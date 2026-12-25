namespace Apia.Memory.Branch.Commit;

/// <summary>An entity that changed, named by its kind and its id.</summary>
public sealed record Changed(Type Entity, Guid Id);
