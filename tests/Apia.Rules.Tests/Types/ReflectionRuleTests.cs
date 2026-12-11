using Apia.Rules.Types;
using Microsoft.CodeAnalysis;
using Xunit;

namespace Apia.Rules.Tests.Types;

public sealed class ReflectionRuleTests
{
    [Theory]
    [InlineData("public class Person { public object Greet() => typeof(Person).GetMethod(\"Greet\")!.Invoke(new Person(), new object[0]); }")]
    [InlineData("public class Person { public string Name { get; } public object Read(Person person) => typeof(Person).GetProperty(\"Name\")!.GetValue(person); }")]
    [InlineData("public class Person { public string Name { get; set; } public void Write(Person person) => typeof(Person).GetProperty(\"Name\")!.SetValue(person, \"Ada\"); }")]
    [InlineData("public class Person { public int Age; public object Read(Person person) => typeof(Person).GetField(\"Age\")!.GetValue(person); }")]
    [InlineData("public class Person { public object Make() => System.Activator.CreateInstance(typeof(Person)); }")]
    [InlineData("public class Person { public object Make() => typeof(Person).GetConstructor(System.Type.EmptyTypes)!.Invoke(new object[0]); }")]
    [InlineData("public class Person { public int Age; public void Write(Person person) => typeof(Person).GetField(\"Age\")!.SetValue(person, 36); }")]
    [InlineData("public class Person { public void Greet() { } public object Of() => typeof(Person).GetMethod(\"Greet\")!.CreateDelegate(typeof(System.Action), new Person()); }")]
    [InlineData("public class Person { public void Greet<T>() { } public object Of() => typeof(Person).GetMethod(\"Greet\")!.MakeGenericMethod(typeof(int)); }")]
    [InlineData("public class Person { public object Call(System.Delegate greet) => greet.DynamicInvoke(); }")]
    [InlineData("public class Person { public object Make() => typeof(Person).InvokeMember(\"Greet\", System.Reflection.BindingFlags.InvokeMethod, null, new Person(), new object[0]); }")]
    public void Rule_ReportsWhatActsOnAnInstance(string snippet) =>
        Assert.Contains(
            "APIA1018",
            new ReportedIds(new ReflectionRule(), snippet)
        );

    [Theory]
    [InlineData("public class Person { public int Count() => typeof(Person).GetMethods().Length; }")]
    [InlineData("public class Person { public object Names() => typeof(Person).GetProperties(); }")]
    [InlineData("public class Person { public bool Is(System.Type other) => other.IsAssignableFrom(typeof(Person)); }")]
    [InlineData("public class Person { public object Of() => typeof(System.Collections.Generic.List<>).MakeGenericType(typeof(int)); }")]
    [InlineData("public class Person { public object Marks() => typeof(Person).GetCustomAttributes(false); }")]
    [InlineData("public class Person { public int Call(System.Func<int> greet) => greet.Invoke(); }")]
    public void Rule_PassesTheInspectionOfAType(string snippet) =>
        Assert.Empty(
            new ReportedIds(new ReflectionRule(), snippet)
        );

    [Fact]
    public void Rule_Fails() =>
        Assert.Equal(
            DiagnosticSeverity.Error,
            new ReflectionRule().SupportedDiagnostics[0].DefaultSeverity
        );
}
