using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Apia.Rules.Types;

/// <summary>
/// Warns of a class or struct that holds no member of its own and inherits none; the empty Terms of a query that asks
/// with no values passes.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class EmptyTypeRule : DiagnosticAnalyzer
{
    private readonly DiagnosticDescriptor descriptor = new(
        "APIA1008",
        "A type carries data or behaviour",
        "'{0}' carries neither data nor behaviour and signals by its name alone. Give it the data it is about, as Deleted(Guid Id) does, or the behaviour it stands for.",
        "Types",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true
    );

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(descriptor);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSymbolAction(Analyze, SymbolKind.NamedType);
    }

    private void Analyze(SymbolAnalysisContext context)
    {
        var type = (INamedTypeSymbol)context.Symbol;
        if (IsRoot(type) && !type.IsNestedTerms() && !CarriesData(type) && !new AuthoredBehaviour(type)
            .Any()
        )
            context.ReportDiagnostic(
                Diagnostic.Create(descriptor, type.Locations[0], type.Name)
            );
    }

    /// <summary>Whether the type is a class or struct its author wrote that inherits from no other class.</summary>
    private static bool IsRoot(INamedTypeSymbol type) =>
        type.TypeKind is TypeKind.Class or TypeKind.Struct && !type.IsStatic && !type.IsImplicitlyDeclared &&
        type.BaseType?.SpecialType is SpecialType.System_Object or SpecialType.System_ValueType;

    private static bool CarriesData(INamedTypeSymbol type) =>
        type.GetMembers()
            .Any(member =>
                member is IFieldSymbol or IPropertySymbol or IEventSymbol && !member.IsImplicitlyDeclared
            );
}
