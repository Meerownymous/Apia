using Marten;

namespace Apia.Tests.Postgres;

/// <summary>A listener of Marten sessions that does nothing.</summary>
public sealed class IdleSessionListener : DocumentSessionListenerBase;
