using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Apia.Rules.Types;

/// <summary>Reports an interface member that carries a body.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class DefaultImplementationRule : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Descriptor = new(
        "APIA1005",
        "An interface member has no body",
        "'{0}.{1}' carries a body. Behaviour belongs in classes: declare the member without a body and implement it in the class that states the decision.",
        "Types",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Descriptor);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSymbolAction(Analyze, SymbolKind.NamedType);
    }

    private static void Analyze(SymbolAnalysisContext context)
    {
        var type = (INamedTypeSymbol)context.Symbol;
        if (type.TypeKind != TypeKind.Interface)
            return;
        foreach (var member in type.GetMembers()
            .Where(IsImplemented)
        )
            context.ReportDiagnostic(
                Diagnostic.Create(Descriptor, member.Locations[0], type.Name, member.Name)
            );
    }

    /// <summary>Whether the member is a method, operator, property or event of its own that is given a body.</summary>
    private static bool IsImplemented(ISymbol member) =>
        !member.IsAbstract &&
        !member.IsImplicitlyDeclared &&
        member switch
        {
            IMethodSymbol method => method.MethodKind is MethodKind.Ordinary or MethodKind.UserDefinedOperator or MethodKind.Conversion,
            IPropertySymbol or IEventSymbol => true,
            _ => false
        };
}
