using Apia;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using ResourcePlanning.UseCases.Teams;
using ResourcePlanning.UseCases.Teams.SharedQueries;

namespace ResourcePlanning.UseCases.Allocations.Deletion;

/// <summary>Deletes an allocation of an employee of the manager's teams.</summary>
public sealed class AllocationDeletion(IBranches branches)
    : UseCaseEnvelope<AllocationDeletion.Wish, OneOf<Deleted, NoSuchAllocation, NotInTeam, StalePlan>>(async (wish, answer) =>
    {
        var branch = branches.Branch();
        var allocation = await branch.Recall()
            .Entity<Allocation>(wish.AllocationId);
        var known = allocation.Match(_ => true, _ => false);
        var employeeId = allocation.Match(foundAllocation => foundAllocation.EmployeeId, _ => Guid.Empty);
        var inTeam = await IsInTeam(branch, wish.ManagerId, employeeId);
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

    /// <summary>Whether the employee is in a team of the manager.</summary>
    private static async Task<bool> IsInTeam(IBranch branch, Guid managerId, Guid employeeId) => await
        branch.Aggregate(
            new TeamsByManagerQuery(managerId)
        )
            .AnyAsync(team => team.MemberIds.Contains(employeeId));
}
