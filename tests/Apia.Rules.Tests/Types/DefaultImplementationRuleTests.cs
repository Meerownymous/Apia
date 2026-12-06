using Apia.Rules.Types;
using Xunit;

namespace Apia.Rules.Tests.Types;

public sealed class DefaultImplementationRuleTests
{
    [Fact]
    public void Rule_ReportsAnInterfaceMethodWithBody()
        => Assert.Contains(
            "APIA1005",
            new ReportedIds(
                new DefaultImplementationRule(),
                "public interface IName { string Name() => \"Ada\"; }"
            )
        );

    [Fact]
    public void Rule_ReportsAnInterfacePropertyWithBody()
        => Assert.Contains(
            "APIA1005",
            new ReportedIds(
                new DefaultImplementationRule(),
                "public interface IName { string Name => \"Ada\"; }"
            )
        );

    [Fact]
    public void Rule_ReportsAnInterfaceOperatorWithBody()
        => Assert.Contains(
            "APIA1005",
            new ReportedIds(
                new DefaultImplementationRule(),
                "public interface IAmount { static IAmount operator +(IAmount left, IAmount right) => left; }"
            )
        );

    [Fact]
    public void Rule_PassesAnInterfaceOfDeclarations()
        => Assert.Empty(
            new ReportedIds(
                new DefaultImplementationRule(),
                "public interface IName { string Name(); static abstract IName Blank(); }"
            )
        );
}
