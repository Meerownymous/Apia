using Apia.Rules.Types;
using Xunit;

namespace Apia.Rules.Tests.Types;

public sealed class AccessibilityRuleTests
{
    [Fact]
    public void Rule_ReportsAnInternalClass() =>
        Assert.Contains(
            "APIA1007",
            new ReportedIds(
                new AccessibilityRule(),
                "internal sealed class Person { }"
            )
        );

    [Fact]
    public void Rule_ReportsATopLevelClassWithoutModifier() =>
        Assert.Contains(
            "APIA1007",
            new ReportedIds(
                new AccessibilityRule(),
                "sealed class Person { }"
            )
        );

    [Fact]
    public void Rule_ReportsAProtectedMethod() =>
        Assert.Contains(
            "APIA1007",
            new ReportedIds(
                new AccessibilityRule(),
                "public abstract class Person { protected abstract string Name(); }"
            )
        );

    [Fact]
    public void Rule_ReportsAnInternalMethod() =>
        Assert.Contains(
            "APIA1007",
            new ReportedIds(
                new AccessibilityRule(),
                "public sealed class Person { internal string Name() => \"Ada\"; }"
            )
        );

    [Fact]
    public void Rule_ReportsAProtectedSetter() =>
        Assert.Contains(
            "APIA1007",
            new ReportedIds(
                new AccessibilityRule(),
                "public abstract class Person { public string Name { get; protected set; } = \"Ada\"; }"
            )
        );

    [Fact]
    public void Rule_PassesThePrimaryConstructorOfAnAbstractClass() =>
        Assert.Empty(
            new ReportedIds(
                new AccessibilityRule(),
                "public abstract class Person(string given) { public string Name() => given; }"
            )
        );

    [Fact]
    public void Rule_ReportsAProtectedConstructor() =>
        Assert.Contains(
            "APIA1007",
            new ReportedIds(
                new AccessibilityRule(),
                "public abstract class Person { protected Person() { } }"
            )
        );

    [Fact]
    public void Rule_PassesPublicAndPrivate() =>
        Assert.Empty(
            new ReportedIds(
                new AccessibilityRule(),
                """
                public sealed class Person
                {
                    private readonly string given = "Ada";
                    public string Name() => Shouted();
                    private string Shouted() => given.ToUpper();
                    private sealed class Nested { }
                }
                """
            )
        );

    [Fact]
    public void Rule_PassesARedeclaredProtectedMember() =>
        Assert.Empty(
            new ReportedIds(
                new AccessibilityRule(),
                """
                public sealed class Refusal : System.Exception
                {
                    public override string Message => "refused";
                }
                public sealed class Comparing : System.Collections.Generic.Comparer<int>
                {
                    public override int Compare(int x, int y) => x - y;
                }
                public sealed class Wait : System.Threading.WaitHandle
                {
                    protected override void Dispose(bool explicitDisposing) { }
                }
                """
            )
        );
}
