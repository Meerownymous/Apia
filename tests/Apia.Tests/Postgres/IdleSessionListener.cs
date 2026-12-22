using Marten;

namespace Apia.Tests.Postgres;

/// <summary>A listener that does nothing with what the sessions tell it.</summary>
public sealed class IdleSessionListener : DocumentSessionListenerBase;
