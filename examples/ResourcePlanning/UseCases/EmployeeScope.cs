using System.Linq.Expressions;
using Apia;
using Apia.Memory.Scope;
using OneOf;

namespace ResourcePlanning.UseCases;

/// <summary>Entities of the given employee alone, who sees them and changes none.</summary>
public sealed class EmployeeScope<T>(Expression<Func<T, Guid>> entityAsEmployeeId, Guid employeeId) : IScope<T>
{
    // Interpreted: compiling costs more than testing the few entities a scope lives for.
    private readonly Lazy<Func<T, Guid>> employeeIdOf = new(() => entityAsEmployeeId.Compile(preferInterpretation: true));

    public bool Includes(T entity) => employeeIdOf.Value(entity) == employeeId;

    public bool CanWrite(T entity) => false;

    public bool CanDelete(T entity) => false;

    public OneOf<Expression<Func<T, bool>>, None> Condition() =>
        Expression.Lambda<Func<T, bool>>(
            Expression.Equal(
                entityAsEmployeeId.Body,
                Expression.Constant(employeeId)
            ),
            entityAsEmployeeId.Parameters
        );
}
