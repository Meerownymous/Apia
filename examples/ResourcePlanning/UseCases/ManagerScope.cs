using System.Linq.Expressions;
using Apia;
using Apia.Memory.Entities;
using Apia.Memory.Scope;
using OneOf;
using ResourcePlanning.UseCases.Allocations;
using ResourcePlanning.UseCases.Teams;

namespace ResourcePlanning.UseCases;

/// <summary>The scope of a manager: every allocation visible, those of the given teams' members changeable.</summary>
public sealed class ManagerScope(IReadOnlyCollection<Team> teams) : IScope<Allocation>
{
    public bool Includes(Allocation entity) => true;

    public bool CanWrite(Allocation entity) => teams.Any(team => team.MemberIds.Contains(entity.EmployeeId));

    public bool CanDelete(Allocation entity) => teams.Any(team => team.MemberIds.Contains(entity.EmployeeId));

    public OneOf<Expression<Func<Allocation, bool>>, None> Condition() =>
        new AlwaysTrue<Allocation>()
            .Statement();
}
