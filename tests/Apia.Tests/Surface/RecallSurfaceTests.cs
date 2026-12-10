using System.Reflection;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Tests.Query;
using Xunit;

namespace Apia.Tests.Surface;

/// <summary>The two sides of a memory stay apart: a recall hands out reads, a branch hands out its own recall.</summary>
public sealed class RecallSurfaceTests
{
    [Theory]
    [ClassData(typeof(ApiaAssemblies))]
    public void Recall_HandsOutNoUnitOfWork(Assembly assembly) =>
        Assert.Empty(
            assembly.GetTypes()
                .Where(declared => typeof(IRecall).IsAssignableFrom(declared))
                .SelectMany(declared =>
                    declared
                        .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                        .Where(member => typeof(IBranch).IsAssignableFrom(member.ReturnType) ||
                                         typeof(IBranches).IsAssignableFrom(member.ReturnType)
                        )
                        .Select(member => $"{declared.Name}.{member.Name}")
                )
        );

    [Theory]
    [ClassData(typeof(ApiaAssemblies))]
    public void Branch_HandsOutNoMemory(Assembly assembly) =>
        Assert.Empty(
            assembly.GetTypes()
                .Where(declared => typeof(IBranch).IsAssignableFrom(declared))
                .SelectMany(declared =>
                    declared
                        .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                        .Where(member => typeof(IMemory).IsAssignableFrom(member.ReturnType) ||
                                         typeof(IBranches).IsAssignableFrom(member.ReturnType)
                        )
                        .Select(member => $"{declared.Name}.{member.Name}")
                )
        );
}
