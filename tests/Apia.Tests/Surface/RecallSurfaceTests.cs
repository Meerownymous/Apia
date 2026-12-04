using System.Reflection;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Tests.Query;
using Xunit;

namespace Apia.Tests.Surface;

/// <summary>
/// What the two sides of a memory keep out of each other's reach. Nothing the library publishes as a
/// recall hands out a unit of work or a source of them, and nothing it publishes as a branch hands out
/// a memory, so a use case that writes reads through its branch and a use case that reads cannot write
/// — see docs/adr/0007-writing-has-its-own-entry.md.
/// </summary>
public sealed class RecallSurfaceTests
{
    [Theory]
    [ClassData(typeof(ApiaAssemblies))]
    public void Recall_HandsOutNoUnitOfWork(Assembly assembly)
        => Assert.Empty(
            assembly.GetTypes()
                .Where(type => typeof(IRecall).IsAssignableFrom(type))
                .SelectMany(type => type
                    .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                    .Where(member => typeof(IBranch).IsAssignableFrom(member.ReturnType) ||
                                     typeof(IBranches).IsAssignableFrom(member.ReturnType))
                    .Select(member => $"{type.Name}.{member.Name}")));

    [Theory]
    [ClassData(typeof(ApiaAssemblies))]
    public void Branch_HandsOutNoMemory(Assembly assembly)
        => Assert.Empty(
            assembly.GetTypes()
                .Where(type => typeof(IBranch).IsAssignableFrom(type))
                .SelectMany(type => type
                    .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                    .Where(member => typeof(IMemory).IsAssignableFrom(member.ReturnType) ||
                                     typeof(IBranches).IsAssignableFrom(member.ReturnType))
                    .Select(member => $"{type.Name}.{member.Name}")));
}
