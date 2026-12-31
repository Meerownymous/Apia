using Apia;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Scope;
using OneOf;
using ResourcePlanning.UseCases.Teams;

namespace ResourcePlanning.UseCases.Allocations.Deletion;

/// <summary>Deletes an allocation if the scopes allow it.</summary>
public sealed class AllocationDeletion(IMemorizing memorizing, IScopes scopes)
    : UseCaseEnvelope<AllocationDeletion.Wish, OneOf<AllocationDeletion.Deleted, NoSuchAllocation, NotInTeam, StalePlan>>(async (wish, answer) =>
    {
        var branch = memorizing.NewBranch();
        var allocation = await branch.Recall()
            .Entities<Allocation>()
            .Entity(wish.AllocationId);
        var employeeId = allocation.Match(foundAllocation => foundAllocation.EmployeeId, _ => Guid.Empty);
        return await answer
            .Require(
                allocation.Match(foundAllocation => true, _ => false),
                () => new NoSuchAllocation(wish.AllocationId)
            ).Require(
                allocation.Match(
                    new EntityScope<Allocation>(scopes).CanDelete,
                    _ => false
                ),
                () => new NotInTeam(employeeId)
            ).Then(async () =>
            {
                await branch.Delete<Allocation>(wish.AllocationId);
                return await branch.Commit()
                    .Match(_ => false, stale => true)
                        ? new StalePlan(employeeId)
                        : new Deleted(wish.AllocationId);
            });
    })
{
    /// <summary>Manager's wish to delete an allocation.</summary>
    public sealed record Wish(Guid ManagerId, Guid AllocationId);

    /// <summary>Outcome: the allocation is gone.</summary>
    public readonly record struct Deleted(Guid AllocationId);
}
