using System.Collections.Immutable;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Apia.Rules.Names;

/// <summary>
/// Reports a name that holds the word type, the media type of raw data and the members of an interface let pass.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PlainNameRule : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor DESCRIPTOR = new(
        "APIA4004",
        "A name leaves the word type out",
        "'{0}' speaks of a type. Name the thing itself: what the parameter 'IBlueprint[] types' takes are 'blueprints'.",
        "Names",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    private static readonly Regex TYPE_WORD = new(
        "(?<![Mm]edia|[Cc]ontent)(?:(?<![A-Za-z])types?|Types?|(?<![A-Z])TYPES?)(?![a-z])"
    );

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(DESCRIPTOR);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(
            Analyze,
            SyntaxKind.ClassDeclaration,
            SyntaxKind.StructDeclaration,
            SyntaxKind.RecordDeclaration,
            SyntaxKind.RecordStructDeclaration,
            SyntaxKind.InterfaceDeclaration,
            SyntaxKind.EnumDeclaration,
            SyntaxKind.EnumMemberDeclaration,
            SyntaxKind.DelegateDeclaration,
            SyntaxKind.MethodDeclaration,
            SyntaxKind.LocalFunctionStatement,
            SyntaxKind.PropertyDeclaration,
            SyntaxKind.VariableDeclarator,
            SyntaxKind.SingleVariableDesignation,
            SyntaxKind.ForEachStatement,
            SyntaxKind.Parameter
        );
    }

    private static void Analyze(SyntaxNodeAnalysisContext context)
    {
        var name = Name(context.Node);
        if (TYPE_WORD.IsMatch(name.ValueText)
            && !IsImposed(
                context.SemanticModel.GetDeclaredSymbol(context.Node, context.CancellationToken)
            )
        )
            context.ReportDiagnostic(
                Diagnostic.Create(DESCRIPTOR, name.GetLocation(), name.ValueText)
            );
    }

    /// <summary>The name that the declaration gives.</summary>
    private static SyntaxToken Name(SyntaxNode declaration) =>
        declaration switch
        {
            BaseTypeDeclarationSyntax declared => declared.Identifier,
            EnumMemberDeclarationSyntax declared => declared.Identifier,
            DelegateDeclarationSyntax declared => declared.Identifier,
            MethodDeclarationSyntax declared => declared.Identifier,
            LocalFunctionStatementSyntax declared => declared.Identifier,
            PropertyDeclarationSyntax declared => declared.Identifier,
            VariableDeclaratorSyntax declared => declared.Identifier,
            SingleVariableDesignationSyntax declared => declared.Identifier,
            ForEachStatementSyntax declared => declared.Identifier,
            ParameterSyntax declared => declared.Identifier,
            _ => default
        };

    /// <summary>Whether the name is given elsewhere, by a base class or by an interface.</summary>
    private static bool IsImposed(ISymbol? symbol) =>
        symbol is IMethodSymbol or IPropertySymbol
        && (
            symbol.IsOverride
            || symbol.ContainingType.AllInterfaces
                .SelectMany(declared => declared.GetMembers(symbol.Name))
                .Any(member =>
                    SymbolEqualityComparer.Default.Equals(
                        symbol.ContainingType.FindImplementationForInterfaceMember(member),
                        symbol
                    )
                )
        );
}
