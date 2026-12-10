using System.Collections.Immutable;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Apia.Rules.Types;

/// <summary>Reports a read of a OneOf through its IsT, AsT or TryPickT members.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class OneOfMatchRule : DiagnosticAnalyzer
{
    private readonly DiagnosticDescriptor descriptor = new(
        "APIA1017",
        "A OneOf is answered with Match",
        "'{0}' reads a OneOf by position. Answer it with Match, one case for each outcome.",
        "Types",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    private readonly Regex positionalMembers = new(@"^(IsT|AsT|TryPickT)\d+$");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(descriptor);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterOperationAction(AnalyzeProperty, OperationKind.PropertyReference);
        context.RegisterOperationAction(AnalyzeInvocation, OperationKind.Invocation);
    }

    private void AnalyzeProperty(OperationAnalysisContext context) =>
        Analyze(context, ((IPropertyReferenceOperation)context.Operation).Property);

    private void AnalyzeInvocation(OperationAnalysisContext context) =>
        Analyze(context, ((IInvocationOperation)context.Operation).TargetMethod);

    private void Analyze(OperationAnalysisContext context, ISymbol member)
    {
        if (positionalMembers.IsMatch(member.Name) && IsOfOneOf(member.ContainingType))
            context.ReportDiagnostic(
                Diagnostic.Create(descriptor, context.Operation.Syntax.GetLocation(), member.Name)
            );
    }

    /// <summary>Whether the type is OneOf or OneOfBase, the package's two unions.</summary>
    private static bool IsOfOneOf(INamedTypeSymbol type) =>
        type.ContainingNamespace.ToDisplayString() == "OneOf" && type.Name is "OneOf" or "OneOfBase";
}
