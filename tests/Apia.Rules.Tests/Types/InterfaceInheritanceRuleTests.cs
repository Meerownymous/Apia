using Apia.Rules.Types;
using Xunit;

namespace Apia.Rules.Tests.Types;

public sealed class InterfaceInheritanceRuleTests
{
    [Fact]
    public void Rule_ReportsAnInterfaceInheritingAnother()
        => Assert.Contains(
            "APIA1004",
            new ReportedIds(
                new InterfaceInheritanceRule(),
                """
                public interface IName { string Name(); }
                public interface IPerson : IName { int Age(); }
                """
            )
        );

    [Fact]
    public void Rule_PassesAnInterfaceStandingAlone()
        => Assert.Empty(
            new ReportedIds(
                new InterfaceInheritanceRule(),
                "public interface IPerson { string Name(); int Age(); }"
            )
        );
}
