using Apia.Identity;

namespace Apia.Composition;

/// <summary>
/// What a memory is to hold, free of any backend: the identities of its types, listed once and built in a storage
/// with <c>In</c>.
/// </summary>
public sealed class Blueprint(params IIdentities[] identities) : IdentitiesEnvelope(
    new JoinedIdentities(identities)
);
