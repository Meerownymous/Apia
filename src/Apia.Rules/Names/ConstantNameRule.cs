using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Apia.Rules.Names;

/// <summary>Reports a constant or a static readonly field whose name holds a small letter.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ConstantNameRule : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor DESCRIPTOR = new(
        "APIA4002",
        "A constant is written in capitals",
        "'{0}' is a constant. A constant is written in capitals and named for the quantity or the thing it is, its unit included, such as MAX_LOG_BYTES.",
        "Names",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(DESCRIPTOR);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSymbolAction(Analyze, SymbolKind.Field);
    }

    private static void Analyze(SymbolAnalysisContext context)
    {
        var field = (IFieldSymbol)context.Symbol;
        if (IsConstant(field) && field.Name.Any(char.IsLower))
            context.ReportDiagnostic(
                Diagnostic.Create(DESCRIPTOR, field.Locations[0], field.Name)
            );
    }

    /// <summary>Whether the field holds one value for good; the members of an enumeration are left out.</summary>
    private static bool IsConstant(IFieldSymbol field) =>
        field.ContainingType.TypeKind != TypeKind.Enum
        && !field.IsImplicitlyDeclared
        && (field.IsConst || (field.IsStatic && field.IsReadOnly));
}
