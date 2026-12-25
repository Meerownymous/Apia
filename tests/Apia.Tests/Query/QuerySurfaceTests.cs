using System.Reflection;
using Apia.Memory;
using Apia.Query;
using Xunit;

namespace Apia.Tests.Query;

/// <summary>
/// Tests that no public member of Apia takes an untyped object, and that queries are used only in few places.
/// </summary>
// These are recalls, warps and other queries.
public sealed class QuerySurfaceTests
{
    [Theory]
    [ClassData(typeof(ApiaAssemblies))]
    public void Member_TakesNoUntypedParameter(Assembly assembly) =>
        Assert.Empty(
            assembly.GetTypes()
                // The compiler itself gives a delegate a constructor and a BeginInvoke that take an object.
                .Where(declared => !declared.IsSubclassOf(typeof(Delegate)))
                .SelectMany(declared =>
                    declared
                        .GetConstructors()
                        .Concat<MethodBase>(
                            declared.GetMethods(
                                BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static |
                                BindingFlags.DeclaredOnly
                            )
                                // An override of a method of System.Object takes an object because System.Object says
                                // so, not because of this library.
                                .Where(member => member.GetBaseDefinition() == member)
                        ).Where(member =>
                            member.GetParameters()
                                .Any(parameter => parameter.ParameterType == typeof(object))
                        ).Select(member => $"{declared.Name}.{member.Name}")
                )
        );

    [Theory]
    [ClassData(typeof(ApiaAssemblies))]
    public void Query_IsNamedOnlyByARecallAWarpOrAQuery(Assembly assembly) =>
        Assert.Empty(
            assembly.GetTypes()
                .Where(declared => !typeof(IRecall).IsAssignableFrom(declared) && !typeof(IWarps).IsAssignableFrom(declared))
                .Where(declared => declared != typeof(IAggregateWarp<,>) && declared != typeof(IProjectionWarp<,>))
                .Where(declared => declared != typeof(AggregateWarpEnvelope<,>) && declared != typeof(ProjectionWarpEnvelope<,>))
                .Where(declared => declared != typeof(WarpSmarts) && declared != typeof(AggregateSmarts))
                .Where(declared => declared != typeof(BranchAggregate<>) && declared != typeof(MemoryAggregate<>))
                .Where(declared =>
                    !declared.GetInterfaces()
                        .Where(answered => answered.IsGenericType)
                        .Select(answered => answered.GetGenericTypeDefinition())
                        .Any(answered => answered == typeof(IAggregateQuery<>) || answered == typeof(IProjectionQuery<>))
                ).Where(declared =>
                    declared
                        .GetMethods(
                            BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly
                        ).SelectMany(member =>
                            member
                                .GetParameters()
                                .Select(parameter => parameter.ParameterType)
                                .Append(member.ReturnType)
                                .Concat(
                                    member.GetGenericArguments()
                                        .SelectMany(asked => asked.GetGenericParameterConstraints())
                                )
                        ).Concat(
                            declared.GetConstructors()
                                .SelectMany(made =>
                                    made.GetParameters()
                                        .Select(parameter => parameter.ParameterType)
                                )
                        ).Concat(
                            declared.GetGenericArguments()
                                .SelectMany(asked => asked.GetGenericParameterConstraints())
                        ).Any(signature => signature.IsGenericType &&
                                          (
                                              signature.GetGenericTypeDefinition() == typeof(IAggregateQuery<>) ||
                                               signature.GetGenericTypeDefinition() == typeof(IProjectionQuery<>)
                                          )
                        )
                ).Select(declared => declared.Name)
        );
}
