using System.Runtime.CompilerServices;
using Apia.Memory.Store;

namespace Apia.Ram;

/// <summary>Turns that any number of callers hold at once, each begun when the noted publication has ended.</summary>
public sealed class PublicationAwaitingGuard(StrongBox<Task> publication)
    : GuardEnvelope(
        new LambdaPairGuard(
            // StrongBox declares its value as maybe missing, and this one always has one.
#pragma warning disable STRICT1024
            () => Volatile.Read(ref publication.Value!),
#pragma warning restore STRICT1024
            () => { }
        )
    );
