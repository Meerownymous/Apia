using Apia.Rules.Names;
using Xunit;

namespace Apia.Rules.Tests.Names;

public sealed class EchoingMethodRuleTests
{
    [Theory]
    [InlineData("public interface IMemory { } public interface IBlueprint { IMemory Memory(IMemory inner); }")]
    [InlineData("public interface IMemory { } public interface IFeature { IMemory Memory<T>(int size, IMemory inner); }")]
    [InlineData("public interface IMemory { } public interface IPlan { System.Threading.Tasks.Task<IMemory> Memory(IMemory inner); }")]
    [InlineData("public class Plan { } public static class PlanSmarts { public static Plan Plan(this Plan plan) => plan; }")]
    public void Rule_ReportsAMethodThatRepeatsWhatItIsHanded(string snippet) =>
        Assert.Contains(
            "APIA4006",
            new ReportedIds(new EchoingMethodRule(), snippet)
        );

    [Theory]
    [InlineData("public interface IMemory { } public interface IBlueprint { IMemory Imprinted(IMemory memory); }")]
    [InlineData("public interface IRecall { } public interface IMemory { IRecall Recall(); }")]
    [InlineData("public interface IMemory { } public interface IPlan { IMemory Memory(string directory); }")]
    public void Rule_PassesAMethodThatNamesTheChangeOrWhatItHandsOut(string snippet) =>
        Assert.Empty(
            new ReportedIds(new EchoingMethodRule(), snippet)
        );
}
