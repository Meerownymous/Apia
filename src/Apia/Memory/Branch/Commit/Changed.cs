namespace Apia.Memory.Branch.Commit;

/// <summary>Changed entity, named by kind and id.</summary>
public sealed record Changed(Type Entity, Guid Id);
