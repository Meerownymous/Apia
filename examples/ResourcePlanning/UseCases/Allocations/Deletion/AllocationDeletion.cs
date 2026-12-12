using Apia;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Scope;
using OneOf;
using ResourcePlanning.UseCases.Teams;

namespace ResourcePlanning.UseCases.Allocations.Deletion;

/// <summary>Deletes an allocation the scopes let be deleted.</summary>
public sealed class AllocationDeletion(IBranches branches, IScopes scopes)
    : UseCaseEnvelope<AllocationDeletion.Wish, OneOf<Deleted, NoSuchAllocation, NotInTeam, StalePlan>>(async (wish, answer) =>
    {
        var branch = branches.Branch();
        var allocation = await branch.Recall()
            .Entity<Allocation>(wish.AllocationId);
        var known = allocation.Match(foundAllocation => true, _ => false);
        var employeeId = allocation.Match(foundAllocation => foundAllocation.EmployeeId, _ => Guid.Empty);
        var inTeam = allocation.Match(scopes.CanDelete, _ => false);
        return await answer.Require(known, () => new NoSuchAllocation(wish.AllocationId))
            .Require(inTeam, () => new NotInTeam(employeeId))
            .Then(async () =>
            {
                await branch.Delete<Allocation>(wish.AllocationId);
                return await branch.Commit() is { Value: Stale } ? new StalePlan(employeeId) : new Deleted(wish.AllocationId);
            });
    })
{
    /// <summary>A manager's wish to delete an allocation of one of their teams.</summary>
    public sealed record Wish(Guid ManagerId, Guid AllocationId);
}
