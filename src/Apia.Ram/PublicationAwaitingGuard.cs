using System.Runtime.CompilerServices;
using Apia.Memory.Store;

namespace Apia.Ram;

/// <summary>Turns that any number of callers hold at once, each begun when the noted publication has ended.</summary>
public sealed class PublicationAwaitingGuard(StrongBox<Task> publication)
    : GuardEnvelope(
        new LambdaPairGuard(
            () => Volatile.Read(ref publication.Value!),
            () => { }
        )
    );
