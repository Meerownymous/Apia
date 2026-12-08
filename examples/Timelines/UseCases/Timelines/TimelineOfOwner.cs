using System.Linq.Expressions;
using Apia;
using Apia.Scope;
using OneOf;

namespace Timelines.UseCases.Timelines;

/// <summary>A timeline belongs to the person who keeps it, who alone reads, changes and removes it.</summary>
public sealed class TimelineOfOwner : IScope<Timeline, Guid>
{
    public bool Includes(Timeline timeline, Guid ownerId) => timeline.OwnerId == ownerId;

    public bool CanWrite(Timeline timeline, Guid ownerId) => timeline.OwnerId == ownerId;

    public bool CanDelete(Timeline timeline, Guid ownerId) => timeline.OwnerId == ownerId;

    public OneOf<Expression<Func<Timeline, bool>>, None> Condition(Guid ownerId) =>
        (Expression<Func<Timeline, bool>>)(timeline => timeline.OwnerId == ownerId);
}
