using System.Linq.Expressions;
using Apia.Composition;
using Apia.Identity;
using Apia.Tests.Entities;
using OneOf;

namespace Apia.Tests.Identity;

/// <summary>The identities of the example entity types, shared by every backend; Note is left out on purpose.</summary>
public sealed class ExampleIdentities : IIdentities
{
    private readonly IIdentities identities =
        new EmptyIdentities()
            .With(new UserId())
            .With(new PostId())
            .With(new CommentId())
            .With(new MeasurementId());

    public OneOf<Expression<Func<T, Guid>>, None> Identity<T>() => identities.Identity<T>();
}
