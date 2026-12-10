using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Apia.Rules.Types;

/// <summary>Reports a public interface member and a public extension method without a doc comment.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class MemberDocumentationRule : DiagnosticAnalyzer
{
    private readonly DiagnosticDescriptor descriptor = new(
        "APIA1015",
        "An interface member and an extension method carry a doc comment",
        "'{0}.{1}' has no doc comment. Document it where it is declared, as behaviour: what it answers, and the exception it throws. A class member that implements it needs none.",
        "Types",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(descriptor);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSymbolAction(Analyze, SymbolKind.Method, SymbolKind.Property, SymbolKind.Event);
    }

    private void Analyze(SymbolAnalysisContext context)
    {
        var member = context.Symbol;
        if (member.IsPubliclyVisible() && !member.IsImplicitlyDeclared && NeedsDocumentation(member) && !member.IsDocumented())
            context.ReportDiagnostic(
                Diagnostic.Create(descriptor, member.Locations[0], member.ContainingType.Name, member.Name)
            );
    }

    /// <summary>Whether no interface documents the member: it is declared by an interface itself, or it extends another type.</summary>
    private static bool NeedsDocumentation(ISymbol member) =>
        member switch
        {
            IMethodSymbol method => method.MethodKind == MethodKind.Ordinary && (method.ContainingType.TypeKind == TypeKind.Interface || method.IsExtensionMethod),
            _ => member.ContainingType.TypeKind == TypeKind.Interface
        };
}
