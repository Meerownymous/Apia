using Apia.Memory.Store;

namespace Apia.Ram;

/// <summary>Turn for many callers at once, after the running publication ends.</summary>
public sealed class PublicationAwaitingGuard(IReplaceableValue<Task> publication)
    : GuardEnvelope(
        new LambdaPairGuard(
            publication.Value,
            () => { }
        )
    );
