using Apia.Composition;
using Apia.Identity;

namespace Apia.Test.Shared.Theories;

/// <summary>
/// What a memory is to hold, free of any backend: the identities of its types, listed once and built in a theory
/// memory with <c>In</c>.
/// </summary>
public sealed class Blueprint(params IIdentities[] identities) : IdentitiesEnvelope(
    new JoinedIdentities(identities)
);
