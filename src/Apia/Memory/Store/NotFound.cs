namespace Apia.Memory.Store;

/// <summary>The answer to an id that holds nothing, naming that <c>Id</c>.</summary>
public readonly record struct NotFound(Guid Id);
