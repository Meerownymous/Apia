using Apia.Identity;

namespace Apia.Tests.Identity;

/// <summary>The identities of the example entity types; Note is left out on purpose.</summary>
public sealed class ExampleIdentities() : IdentitiesEnvelope(() =>
    new ExampleBlueprints()
        .Identities()
);
