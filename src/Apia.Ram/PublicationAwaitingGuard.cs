using System.Runtime.CompilerServices;
using Apia.Memory.Store;

namespace Apia.Ram;

/// <summary>A turn that many callers have at the same time, once the running publication has ended.</summary>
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
