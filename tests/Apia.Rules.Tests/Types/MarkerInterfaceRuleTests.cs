using Apia.Rules.Types;
using Xunit;

namespace Apia.Rules.Tests.Types;

public sealed class MarkerInterfaceRuleTests
{
    [Fact]
    public void Rule_ReportsAnInterfaceWithoutMembers()
        => Assert.Contains(
            "APIA1006",
            new ReportedIds(
                new MarkerInterfaceRule(),
                "public interface IEntity { }"
            )
        );

    [Fact]
    public void Rule_ReportsAnInterfaceHoldingOnlyAConstant()
        => Assert.Contains(
            "APIA1006",
            new ReportedIds(
                new MarkerInterfaceRule(),
                "public interface IEntity { const int Version = 1; }"
            )
        );

    [Fact]
    public void Rule_PassesAnInterfaceWithMembers()
        => Assert.Empty(
            new ReportedIds(
                new MarkerInterfaceRule(),
                "public interface IEntity { System.Guid Id(); }"
            )
        );
}
