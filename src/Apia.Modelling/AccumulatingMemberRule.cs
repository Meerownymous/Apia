using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Apia.Modelling;

/// <summary>Rule that warns if a saved entity computes a number or collection from its own old value.</summary>
// Example: <c>account with { Total = account.Total + 1 }</c>.
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class AccumulatingMemberRule : DiagnosticAnalyzer
{
    private readonly DiagnosticDescriptor descriptor = new(
        "APIA7001",
        "An entity that many change at once is many entities",
        "'{0}.{1}' is made from its own old value, so of two branches that change it at once one is Stale. Where "
        + "many may change it at once, save one entity for each event and count them with a query. A limited supply "
        + "is one entity for each unit. Where one writer owns it, suppress this warning and say why.",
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

    /// <summary>Reports members of saved entities made from their own old value.</summary>
    private void AnalyzeCompilation(CompilationStartAnalysisContext context)
    {
        if (context.Compilation.GetTypeByMetadataName("Apia.Memory.Branch.IBranch") is { } branch)
        {
            var savedEntities = new ConcurrentDictionary<ITypeSymbol, bool>(SymbolEqualityComparer.Default);
            var accumulations = new ConcurrentQueue<ISimpleAssignmentOperation>();
            context.RegisterOperationAction(
                callContext => NoteSavedEntity(callContext, branch, savedEntities),
                OperationKind.Invocation
            );
            context.RegisterOperationAction(
                // Roslyn hands over each operation as its base interface.
#pragma warning disable STRICT1021
                changeContext => NoteAccumulations((IWithOperation)changeContext.Operation, accumulations),
#pragma warning restore STRICT1021
                OperationKind.With
            );
            context.RegisterCompilationEndAction(endContext => ReportAccumulations(endContext, savedEntities, accumulations));
        }
    }

    /// <summary>Notes the entity if the call saves it in a branch.</summary>
    private static void NoteSavedEntity(OperationAnalysisContext context, INamedTypeSymbol branch, ConcurrentDictionary<ITypeSymbol, bool> savedEntities)
    {
        // Roslyn tells symbols and operations apart by their class alone.
#pragma warning disable STRICT1022
        if (context.Operation is IInvocationOperation { TargetMethod: var method } && Saves(method, branch))
#pragma warning restore STRICT1022
            savedEntities.TryAdd(method.TypeArguments[0], true);
    }

    /// <summary>Notes members of the changed record made from their own old value.</summary>
    private static void NoteAccumulations(IWithOperation change, ConcurrentQueue<ISimpleAssignmentOperation> accumulations)
    {
        foreach (var assignment in change.Initializer.Initializers.OfType<ISimpleAssignmentOperation>())
            if (Accumulates(assignment, change.Operand))
                accumulations.Enqueue(assignment);
    }

    /// <summary>Reports noted members whose record is saved, alone or inside another record.</summary>
    private void ReportAccumulations(CompilationAnalysisContext context, ConcurrentDictionary<ITypeSymbol, bool> savedEntities, ConcurrentQueue<ISimpleAssignmentOperation> accumulations)
    {
        foreach (var accumulation in accumulations)
            if (ChangedRecords(accumulation) is { Count: > 0 } changedRecords &&
                changedRecords.Any(savedEntities.ContainsKey) &&
                // Roslyn tells symbols and operations apart by their class alone.
#pragma warning disable STRICT1022
                accumulation.Target is IPropertyReferenceOperation { Property: var member }
#pragma warning restore STRICT1022
            )
                context.ReportDiagnostic(
                    Diagnostic.Create(descriptor, accumulation.Syntax.GetLocation(), changedRecords[0].Name, member.Name)
                );
    }

    /// <summary>Record the assignment changes, and every changed record around it.</summary>
    private static IReadOnlyList<ITypeSymbol> ChangedRecords(ISimpleAssignmentOperation assignment) =>
        EnclosingOperations(assignment)
            .OfType<IWithOperation>()
            .Select(change => change.Type)
            .OfType<ITypeSymbol>()
            .ToList();

    /// <summary>Whether the method is Save of a branch.</summary>
    private static bool Saves(IMethodSymbol method, INamedTypeSymbol branch) =>
        method is { Name: "Save", TypeArguments.Length: 1 } &&
        (SymbolEqualityComparer.Default.Equals(method.ContainingType, branch) ||
         method.ContainingType.AllInterfaces.Contains(branch, SymbolEqualityComparer.Default)
        );

    /// <summary>Whether the member gets a value made from its own old value.</summary>
    private static bool Accumulates(ISimpleAssignmentOperation assignment, IOperation changedRecord) =>
        // Roslyn tells symbols and operations apart by their class alone.
#pragma warning disable STRICT1022
        assignment.Target is IPropertyReferenceOperation { Property: var member } &&
#pragma warning restore STRICT1022
        Values(assignment)
            .Any(value =>
                value.DescendantsAndSelf()
                    .OfType<IPropertyReferenceOperation>()
                    .Where(read => Reads(read, member, changedRecord))
                    .Any(read => Accumulates(read, value, member.Type))
            );

    /// <summary>
    /// Whether the value adds to or subtracts from the number read, or makes a collection from the one read.
    /// </summary>
    private static bool Accumulates(IOperation read, IOperation value, ITypeSymbol memberType)
    {
        var enclosingOperations = EnclosingOperations(read)
            .TakeWhile(operation => operation != value.Parent)
            .ToList();
        // A comparison only checks the old value, which then is no part of the new one.
        return enclosingOperations.All(operation => operation.Type?.SpecialType != SpecialType.System_Boolean) &&
            enclosingOperations.Any(operation =>
                IsNumber(memberType) && AddsOrSubtracts(operation) ||
                IsCollection(memberType) && MakesCollection(operation)
            );
    }

    /// <summary>Assigned value, and the first value of each local variable in it.</summary>
    private static IEnumerable<IOperation> Values(ISimpleAssignmentOperation assignment) =>
        assignment.Value.DescendantsAndSelf()
            .OfType<ILocalReferenceOperation>()
            .SelectMany(reference => reference.Local.DeclaringSyntaxReferences)
            .Select(declaration => declaration.GetSyntax())
            .OfType<VariableDeclaratorSyntax>()
            .Select(declarator => declarator.Initializer)
            .OfType<EqualsValueClauseSyntax>()
            .Select(initializer => assignment.SemanticModel?.GetOperation(initializer.Value))
            .OfType<IOperation>()
            .Prepend(assignment.Value);

    /// <summary>Whether the operation reads this member of the changed record.</summary>
    private static bool Reads(IPropertyReferenceOperation read, IPropertySymbol member, IOperation changedRecord) =>
        SymbolEqualityComparer.Default.Equals(read.Property, member) &&
        read.Instance is { } owner &&
        // Roslyn tells symbols and operations apart by their class alone.
#pragma warning disable STRICT1022
        (owner is IInstanceReferenceOperation && changedRecord is IInstanceReferenceOperation ||
#pragma warning restore STRICT1022
         SyntaxFactory.AreEquivalent(owner.Syntax, changedRecord.Syntax)
        );

    /// <summary>Operations around this one, innermost first.</summary>
    private static IEnumerable<IOperation> EnclosingOperations(IOperation operation)
    {
        var enclosingOperation = operation.Parent;
        while (enclosingOperation is { } found)
        {
            yield return found;
            enclosingOperation = found.Parent;
        }
    }

    private static bool AddsOrSubtracts(IOperation operation) =>
        // Roslyn tells symbols and operations apart by their class alone.
#pragma warning disable STRICT1022
        operation is IBinaryOperation { OperatorKind: BinaryOperatorKind.Add or BinaryOperatorKind.Subtract };
#pragma warning restore STRICT1022

    private static bool MakesCollection(IOperation operation) =>
        // Roslyn tells symbols and operations apart by their class alone.
#pragma warning disable STRICT1022
        operation is ISpreadOperation ||
        operation is IInvocationOperation or IObjectCreationOperation && operation.Type is { } madeType && IsCollection(madeType);
#pragma warning restore STRICT1022

    /// <summary>Whether the value is a number, nullable or not.</summary>
    private static bool IsNumber(ITypeSymbol valueType) =>
        // Roslyn tells symbols and operations apart by their class alone.
#pragma warning disable STRICT1022
        (valueType is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } optionalType
#pragma warning restore STRICT1022
            ? optionalType.TypeArguments[0]
            : valueType
        ).SpecialType is >= SpecialType.System_SByte and <= SpecialType.System_Double;

    /// <summary>Whether the value is a collection.</summary>
    // A text is none here.
    private static bool IsCollection(ITypeSymbol valueType) =>
        valueType.SpecialType != SpecialType.System_String &&
        valueType.AllInterfaces.Any(worn => worn.SpecialType == SpecialType.System_Collections_IEnumerable);
}
