using System.Linq.Expressions;
using Apia;
using Apia.Scope;
using OneOf;

namespace Timelines.UseCases.Tags;

/// <summary>A tag belongs to the person who labelled the post, who alone reads, changes and removes it.</summary>
public sealed class TagOfOwner : IScope<Tag, Guid>
{
    public bool Includes(Tag tag, Guid ownerId) => tag.OwnerId == ownerId;

    public bool CanWrite(Tag tag, Guid ownerId) => tag.OwnerId == ownerId;

    public bool CanDelete(Tag tag, Guid ownerId) => tag.OwnerId == ownerId;

    public OneOf<Expression<Func<Tag, bool>>, None> Condition(Guid ownerId) =>
        (Expression<Func<Tag, bool>>)(tag => tag.OwnerId == ownerId);
}
