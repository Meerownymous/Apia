using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Apia.Rules.Names;

/// <summary>Reports a constant whose name holds a small letter, and any other member written in capitals.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ConstantNameRule : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor descriptor = new(
        "APIA4002",
        "Constants alone are written in capitals",
        "'{0}': a const is written in capitals, such as MAX_LOG_BYTES, and every other member in small letters, a static readonly field included",
        "Names",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(descriptor);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSymbolAction(Analyze, SymbolKind.Field, SymbolKind.Property, SymbolKind.Method);
    }

    private static void Analyze(SymbolAnalysisContext context)
    {
        var member = context.Symbol;
        if (IsNamed(member) && IsConstant(member) != IsInCapitals(member.Name))
            context.ReportDiagnostic(
                Diagnostic.Create(descriptor, member.Locations[0], member.Name)
            );
    }

    /// <summary>Whether the code gives the member its name; the members of an enumeration are left out.</summary>
    private static bool IsNamed(ISymbol member) =>
        member.ContainingType.TypeKind != TypeKind.Enum
        && !member.IsImplicitlyDeclared
        && member.CanBeReferencedByName;

    private static bool IsConstant(ISymbol member) =>
        member is IFieldSymbol { IsConst: true };

    private static bool IsInCapitals(string name) =>
        name.Any(char.IsUpper) && !name.Any(char.IsLower);
}
