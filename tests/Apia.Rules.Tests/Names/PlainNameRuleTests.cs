using Apia.Rules.Names;
using Xunit;

namespace Apia.Rules.Tests.Names;

public sealed class PlainNameRuleTests
{
    [Theory]
    [InlineData("public class Plan(string[] types) { }")]
    [InlineData("public class Plan { public void Draw(string type) { } }")]
    [InlineData("public class Plan { private readonly int entityType = 1; }")]
    [InlineData("public class Plan { private const int ROWS_PER_TYPE = 1; }")]
    [InlineData("public class Plan { private static string TypeName() => \"\"; }")]
    [InlineData("public class Plan { public void Draw_Fails_OnABlobType() { } }")]
    [InlineData("public record Change(string EntityType);")]
    [InlineData("public class TypeLog { }")]
    [InlineData("public class Plan { public void Draw() { foreach (var type in new[] { 1 }) { } } }")]
    [InlineData("public class Plan { public System.Func<int, int> Draw() => type => type; }")]
    public void Rule_ReportsANameThatSpeaksOfAType(string snippet) =>
        Assert.Contains(
            "APIA4004",
            new ReportedIds(new PlainNameRule(), snippet)
        );

    [Theory]
    [InlineData("public class Plan(string[] blueprints) { }")]
    [InlineData("public record Picture(string MediaType);")]
    [InlineData("public class Plan { public void Draw(string typed, string contentType) { } }")]
    [InlineData("public interface IPlan { } public class Plan : System.Attribute { public override object TypeId => 1; }")]
    [InlineData("public class Plan { public System.Type Draw() => typeof(int).DeclaringType!; }")]
    public void Rule_PassesANameOfTheThing(string snippet) =>
        Assert.Empty(
            new ReportedIds(new PlainNameRule(), snippet)
        );
}
