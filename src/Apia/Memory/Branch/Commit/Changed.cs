namespace Apia.Memory.Branch.Commit;

/// <summary>Changed entity, identified by its kind and id.</summary>
public sealed record Changed(Type Entity, Guid Id);
