using System.Reflection;
using Apia.Composition;
using Apia.Memory;
using Apia.Query;
using Xunit;

namespace Apia.Tests.Query;

/// <summary>The library asks queries typed, through a recall or a warp, and a query wraps one.</summary>
public sealed class QuerySurfaceTests
{
    [Theory]
    [ClassData(typeof(ApiaAssemblies))]
    public void Member_TakesNoUntypedParameter(Assembly assembly) =>
        Assert.Empty(
            assembly.GetTypes()
                .SelectMany(type =>
                    type
                        .GetConstructors()
                        .Concat<MethodBase>(
                            type.GetMethods(
                                BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static |
                                BindingFlags.DeclaredOnly
                            )
                                // An override of a member System.Object declares takes an object because
                                // System.Object says so, which is not this library asking for one.
                                .Where(member => member.GetBaseDefinition() == member)
                        )
                        .Where(member =>
                            member.GetParameters()
                                .Any(parameter => parameter.ParameterType == typeof(object))
                        )
                        .Select(member => $"{type.Name}.{member.Name}")
                )
        );

    [Theory]
    [ClassData(typeof(ApiaAssemblies))]
    public void Query_IsNamedOnlyByARecallAWarpOrAQuery(Assembly assembly) =>
        Assert.Empty(
            assembly.GetTypes()
                .Where(type => !typeof(IRecall).IsAssignableFrom(type) && !typeof(IWarps).IsAssignableFrom(type))
                .Where(type => type != typeof(IAggregateWarp<,>) && type != typeof(IProjectionWarp<,>))
                .Where(type => type != typeof(AggregateWarpEnvelope<,>) && type != typeof(ProjectionWarpEnvelope<,>))
                .Where(type => type != typeof(WarpSmarts) && type != typeof(QuerySmarts))
                .Where(type =>
                    !type.GetInterfaces()
                        .Where(answered => answered.IsGenericType)
                        .Select(answered => answered.GetGenericTypeDefinition())
                        .Any(answered => answered == typeof(IAggregateQuery<>) || answered == typeof(IProjectionQuery<>))
                )
                .Where(type =>
                    type
                        .GetMethods(
                            BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly
                        )
                        .SelectMany(member =>
                            member
                                .GetParameters()
                                .Select(parameter => parameter.ParameterType)
                                .Append(member.ReturnType)
                                .Concat(
                                    member.GetGenericArguments()
                                        .SelectMany(asked => asked.GetGenericParameterConstraints())
                                )
                        )
                        .Concat(
                            type.GetConstructors()
                                .SelectMany(made =>
                                    made.GetParameters()
                                        .Select(parameter => parameter.ParameterType)
                                )
                        )
                        .Concat(
                            type.GetGenericArguments()
                                .SelectMany(asked => asked.GetGenericParameterConstraints())
                        )
                        .Any(signature => signature.IsGenericType &&
                                          (
                                              signature.GetGenericTypeDefinition() == typeof(IAggregateQuery<>) ||
                                               signature.GetGenericTypeDefinition() == typeof(IProjectionQuery<>)
                                          )
                        )
                )
                .Select(type => type.Name)
        );
}
