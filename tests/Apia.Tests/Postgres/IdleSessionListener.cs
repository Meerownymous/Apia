using Marten;

namespace Apia.Tests.Postgres;

/// <summary>Listener of Marten sessions that does nothing.</summary>
public sealed class IdleSessionListener : DocumentSessionListenerBase;
