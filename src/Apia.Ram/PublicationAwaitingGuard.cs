using System.Runtime.CompilerServices;
using Apia.Memory.Store;

namespace Apia.Ram;

/// <summary>Turn for many callers at once, after the running publication ends.</summary>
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
