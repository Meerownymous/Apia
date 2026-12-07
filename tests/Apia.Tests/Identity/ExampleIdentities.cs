using Apia.Composition;
using Apia.Identity;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

/// <summary>The identities of the example entity types, shared by every backend; Note is left out on purpose.</summary>
public sealed class ExampleIdentities() : IdentitiesEnvelope(
    new EmptyIdentities()
        .With(new UserId())
        .With(new PostId())
        .With(new CommentId())
        .With(new MeasurementId())
);
