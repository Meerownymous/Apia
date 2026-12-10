using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Apia.Rules.Types;

/// <summary>
/// Reports a call that goes beyond inspecting a type: one that invokes a method, reads or writes a value, or makes an
/// instance through reflection.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ReflectionRule : DiagnosticAnalyzer
{
    private readonly DiagnosticDescriptor descriptor = new(
        "APIA1018",
        "Reflection inspects types",
        "'{0}' acts on an instance through reflection. Reflection inspects types: call the member, or make the instance, through an interface.",
        "Types",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    // Each type with the methods of it that act on an instance: the rest of reflection reads the shape of a type.
    private readonly ImmutableDictionary<string, ImmutableHashSet<string>> actingMethodsByType = ImmutableDictionary<string, ImmutableHashSet<string>>.Empty
        .Add("System.Reflection.MethodBase", ImmutableHashSet.Create("Invoke"))
        .Add("System.Reflection.ConstructorInfo", ImmutableHashSet.Create("Invoke"))
        .Add("System.Reflection.MethodInfo", ImmutableHashSet.Create("CreateDelegate", "MakeGenericMethod"))
        .Add("System.Reflection.PropertyInfo", ImmutableHashSet.Create("GetValue", "SetValue"))
        .Add("System.Reflection.FieldInfo", ImmutableHashSet.Create("GetValue", "SetValue"))
        .Add("System.Reflection.Assembly", ImmutableHashSet.Create("CreateInstance"))
        .Add("System.Type", ImmutableHashSet.Create("InvokeMember"))
        .Add("System.Activator", ImmutableHashSet.Create("CreateInstance"))
        .Add("System.Delegate", ImmutableHashSet.Create("DynamicInvoke", "CreateDelegate"));

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(descriptor);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterOperationAction(Analyze, OperationKind.Invocation);
    }

    private void Analyze(OperationAnalysisContext context)
    {
        var method = ((IInvocationOperation)context.Operation).TargetMethod;
        if (actingMethodsByType.TryGetValue(method.ContainingType.ToDisplayString(), out var actingMethods) && actingMethods.Contains(method.Name))
            context.ReportDiagnostic(
                Diagnostic.Create(descriptor, context.Operation.Syntax.GetLocation(), $"{method.ContainingType.Name}.{method.Name}")
            );
    }
}
