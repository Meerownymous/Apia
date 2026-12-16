using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Apia.Modelling;

/// <summary>Warns of a saved entity whose number or collection is made from its own old value.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class AccumulatingMemberRule : DiagnosticAnalyzer
{
    private readonly DiagnosticDescriptor descriptor = new(
        "APIA7001",
        "An entity that many change at once is many entities",
        "'{0}.{1}' is made from its own old value, so of two branches that change it at once one is Stale. Where many may change it at once, save one entity for each event and count them with a query, or one entity for each unit of a limited supply. Where one writer owns it, suppress this warning and say why.",
        "Modelling",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: "https://github.com/Meerownymous/Apia#hot-entities",
        customTags: WellKnownDiagnosticTags.CompilationEnd
    );

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(descriptor);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(AnalyzeCompilation);
    }

    /// <summary>Reports every accumulating member of the entities that the compilation saves.</summary>
    private void AnalyzeCompilation(CompilationStartAnalysisContext context)
    {
        if (context.Compilation.GetTypeByMetadataName("Apia.Memory.Branch.IBranch") is { } branch)
        {
            var savedEntities = new ConcurrentDictionary<ITypeSymbol, bool>(SymbolEqualityComparer.Default);
            var accumulations = new ConcurrentQueue<ISimpleAssignmentOperation>();
            context.RegisterOperationAction(
                operation =>
                {
                    var call = (IInvocationOperation)operation.Operation;
                    if (Saves(call.TargetMethod, branch))
                        savedEntities.TryAdd(call.TargetMethod.TypeArguments[0], true);
                },
                OperationKind.Invocation
            );
            context.RegisterOperationAction(
                operation =>
                {
                    var changed = (IWithOperation)operation.Operation;
                    foreach (var assignment in changed.Initializer.Initializers.OfType<ISimpleAssignmentOperation>())
                        if (Accumulates(assignment, changed.Operand))
                            accumulations.Enqueue(assignment);
                },
                OperationKind.With
            );
            context.RegisterCompilationEndAction(ended =>
            {
                foreach (var accumulation in accumulations)
                    if (accumulation.Target is IPropertyReferenceOperation { Property: var member } &&
                        savedEntities.ContainsKey(member.ContainingType)
                    )
                        ended.ReportDiagnostic(
                            Diagnostic.Create(
                                descriptor,
                                accumulation.Syntax.GetLocation(),
                                member.ContainingType.Name,
                                member.Name
                            )
                        );
            });
        }
    }

    /// <summary>Whether the method is the Save of a branch.</summary>
    private static bool Saves(IMethodSymbol method, INamedTypeSymbol branch) =>
        method is { Name: "Save", TypeArguments.Length: 1 } &&
        (SymbolEqualityComparer.Default.Equals(method.ContainingType, branch) ||
         method.ContainingType.AllInterfaces.Contains(branch, SymbolEqualityComparer.Default)
        );

    /// <summary>Whether the value adds to or takes from what the assigned member of the entity held.</summary>
    private static bool Accumulates(ISimpleAssignmentOperation assignment, IOperation entity) =>
        assignment.Target is IPropertyReferenceOperation { Property: var member } &&
        assignment.Value.DescendantsAndSelf()
            .OfType<IPropertyReferenceOperation>()
            .Where(read => Reads(read, member, entity))
            .Any(read =>
                Enclosing(read, assignment)
                    .Any(around => IsNumber(member.Type) && IsSum(around) || IsCollection(member.Type) && IsCollecting(around))
            );

    /// <summary>Whether the operation reads the member of the very entity that is changed.</summary>
    private static bool Reads(IPropertyReferenceOperation read, IPropertySymbol member, IOperation entity) =>
        SymbolEqualityComparer.Default.Equals(read.Property, member) &&
        read.Instance is { } origin &&
        SyntaxFactory.AreEquivalent(origin.Syntax, entity.Syntax);

    /// <summary>The operations around the read, up to the assignment.</summary>
    private static IEnumerable<IOperation> Enclosing(IOperation read, IOperation assignment) =>
        read.Parent is { } around && around != assignment
            ?
            [
                around,
                ..Enclosing(around, assignment)
            ]
            : [];

    /// <summary>Whether the operation adds or subtracts.</summary>
    private static bool IsSum(IOperation operation) =>
        operation is IBinaryOperation { OperatorKind: BinaryOperatorKind.Add or BinaryOperatorKind.Subtract };

    /// <summary>Whether the operation makes a collection of what it holds.</summary>
    private static bool IsCollecting(IOperation operation) =>
        operation is IInvocationOperation or ISpreadOperation or IObjectCreationOperation;

    /// <summary>Whether the member holds a number, or none.</summary>
    private static bool IsNumber(ITypeSymbol member) =>
        (member is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } optional
            ? optional.TypeArguments[0]
            : member
        ).SpecialType is >= SpecialType.System_SByte and <= SpecialType.System_Double;

    /// <summary>Whether the member holds a collection; a text passes.</summary>
    private static bool IsCollection(ITypeSymbol member) =>
        member.SpecialType != SpecialType.System_String &&
        member.AllInterfaces.Any(worn => worn.SpecialType == SpecialType.System_Collections_IEnumerable);
}
