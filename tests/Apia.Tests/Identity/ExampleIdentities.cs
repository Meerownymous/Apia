using Apia.Identity;

namespace Apia.Tests.Identity;

/// <summary>Identities of the example entities.</summary>
// Note is missing here on purpose.
public sealed class ExampleIdentities() : IdentitiesEnvelope(() =>
    new ExampleBlueprint()
        .Identities()
);
