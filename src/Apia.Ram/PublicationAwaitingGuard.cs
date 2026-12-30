using Apia.Memory.Store;

namespace Apia.Ram;

/// <summary>Guard that lets many callers in at once, after the running publication has ended.</summary>
public sealed class PublicationAwaitingGuard(IReplaceableValue<Task> publication)
    : GuardEnvelope(
        new LambdaPairGuard(
            publication.Value,
            () => { }
        )
    );
