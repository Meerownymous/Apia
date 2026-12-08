using Apia.Composition;
using Apia.Identity;

namespace Apia.Tests.Identity;

/// <summary>The identities of the example entity types, shared by every backend; Note is left out on purpose.</summary>
public sealed class ExampleIdentities() : IdentitiesEnvelope(
    new EmptyIdentities()
        .With(new UserIdentity())
        .With(new PostIdentity())
        .With(new CommentIdentity())
        .With(new MeasurementIdentity())
        .With(new ConcertIdentity())
);
