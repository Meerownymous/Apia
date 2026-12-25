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

/// <summary>Warns of a saved entity whose number or collection is made from its own old value.</summary>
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

    /// <summary>Reports every accumulating member of the entities that the compilation saves.</summary>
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
                changeContext => NoteAccumulations(changeContext, accumulations),
                OperationKind.With
            );
            context.RegisterCompilationEndAction(endContext => ReportAccumulations(endContext, savedEntities, accumulations));
        }
    }

    /// <summary>Notes the entity that the call hands to the Save of a branch.</summary>
    private static void NoteSavedEntity(OperationAnalysisContext context, INamedTypeSymbol branch, ConcurrentDictionary<ITypeSymbol, bool> savedEntities)
    {
        if (context.Operation is IInvocationOperation { TargetMethod: var method } && Saves(method, branch))
            savedEntities.TryAdd(method.TypeArguments[0], true);
    }

    /// <summary>Notes every accumulating member of the changed record.</summary>
    private static void NoteAccumulations(OperationAnalysisContext context, ConcurrentQueue<ISimpleAssignmentOperation> accumulations)
    {
        var change = (IWithOperation)context.Operation;
        foreach (var assignment in change.Initializer.Initializers.OfType<ISimpleAssignmentOperation>())
            if (Accumulates(assignment, change.Operand))
                accumulations.Enqueue(assignment);
    }

    /// <summary>Reports the accumulations that end in a saved entity.</summary>
    private void ReportAccumulations(CompilationAnalysisContext context, ConcurrentDictionary<ITypeSymbol, bool> savedEntities, ConcurrentQueue<ISimpleAssignmentOperation> accumulations)
    {
        foreach (var accumulation in accumulations)
            if (ChangedRecords(accumulation) is { Count: > 0 } changedRecords &&
                changedRecords.Any(savedEntities.ContainsKey) &&
                accumulation.Target is IPropertyReferenceOperation { Property: var member }
            )
                context.ReportDiagnostic(
                    Diagnostic.Create(descriptor, accumulation.Syntax.GetLocation(), changedRecords[0].Name, member.Name)
                );
    }

    /// <summary>The record that the assignment changes, and every record around it that is changed by it.</summary>
    private static IReadOnlyList<ITypeSymbol> ChangedRecords(ISimpleAssignmentOperation assignment) =>
        EnclosingOperations(assignment)
            .OfType<IWithOperation>()
            .Select(change => change.Type)
            .OfType<ITypeSymbol>()
            .ToList();

    /// <summary>Whether the method is the Save of a branch.</summary>
    private static bool Saves(IMethodSymbol method, INamedTypeSymbol branch) =>
        method is { Name: "Save", TypeArguments.Length: 1 } &&
        (SymbolEqualityComparer.Default.Equals(method.ContainingType, branch) ||
         method.ContainingType.AllInterfaces.Contains(branch, SymbolEqualityComparer.Default)
        );

    /// <summary>Whether the assigned member of the record is made from what it held.</summary>
    private static bool Accumulates(ISimpleAssignmentOperation assignment, IOperation changedRecord) =>
        assignment.Target is IPropertyReferenceOperation { Property: var member } &&
        Values(assignment)
            .Any(value =>
                value.DescendantsAndSelf()
                    .OfType<IPropertyReferenceOperation>()
                    .Where(read => Reads(read, member, changedRecord))
                    .Any(read => Accumulates(read, value, member.Type))
            );

    /// <summary>Whether the value adds to the number it reads, subtracts from it, or makes a collection of the one it reads.</summary>
    private static bool Accumulates(IOperation read, IOperation value, ITypeSymbol memberType)
    {
        var enclosingOperations = EnclosingOperations(read)
            .TakeWhile(operation => operation != value.Parent)
            .ToList();
        // A comparison asks the old value something and leaves it out of the new one.
        return enclosingOperations.All(operation => operation.Type?.SpecialType != SpecialType.System_Boolean) &&
            enclosingOperations.Any(operation =>
                IsNumber(memberType) && AddsOrSubtracts(operation) ||
                IsCollection(memberType) && MakesCollection(operation)
            );
    }

    /// <summary>The assigned value, and the first value of every local in it.</summary>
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

    /// <summary>Whether the operation reads the member of the very record that is changed.</summary>
    private static bool Reads(IPropertyReferenceOperation read, IPropertySymbol member, IOperation changedRecord) =>
        SymbolEqualityComparer.Default.Equals(read.Property, member) &&
        read.Instance is { } owner &&
        (owner is IInstanceReferenceOperation && changedRecord is IInstanceReferenceOperation ||
         SyntaxFactory.AreEquivalent(owner.Syntax, changedRecord.Syntax)
        );

    /// <summary>Every operation around the given one, the nearest first.</summary>
    private static IEnumerable<IOperation> EnclosingOperations(IOperation operation)
    {
        var enclosingOperation = operation.Parent;
        while (enclosingOperation is { } found)
        {
            yield return found;
            enclosingOperation = found.Parent;
        }
    }

    /// <summary>Whether the operation adds or subtracts.</summary>
    private static bool AddsOrSubtracts(IOperation operation) =>
        operation is IBinaryOperation { OperatorKind: BinaryOperatorKind.Add or BinaryOperatorKind.Subtract };

    /// <summary>Whether the operation makes a collection of what it holds.</summary>
    private static bool MakesCollection(IOperation operation) =>
        operation is ISpreadOperation ||
        operation is IInvocationOperation or IObjectCreationOperation && operation.Type is { } madeType && IsCollection(madeType);

    /// <summary>Whether the value is a number, an optional one included.</summary>
    private static bool IsNumber(ITypeSymbol valueType) =>
        (valueType is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } optionalType
            ? optionalType.TypeArguments[0]
            : valueType
        ).SpecialType is >= SpecialType.System_SByte and <= SpecialType.System_Double;

    /// <summary>Whether the value is a collection other than a text.</summary>
    private static bool IsCollection(ITypeSymbol valueType) =>
        valueType.SpecialType != SpecialType.System_String &&
        valueType.AllInterfaces.Any(worn => worn.SpecialType == SpecialType.System_Collections_IEnumerable);
}
