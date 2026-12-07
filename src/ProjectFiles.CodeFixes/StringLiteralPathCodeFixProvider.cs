namespace ProjectFiles.CodeFixes;

/// <summary>
/// Replaces a string literal path with the generated property for it:
/// File.ReadAllText("Config/appsettings.json") becomes
/// File.ReadAllText(ProjectFiles.Config.appsettings_json).
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(StringLiteralPathCodeFixProvider))]
[Shared]
public class StringLiteralPathCodeFixProvider : CodeFixProvider
{
    const string title = "Use the generated property";

    public override ImmutableArray<string> FixableDiagnosticIds { get; } =
        [DiagnosticDescriptors.PROJFILES009.Id];

    public override FixAllProvider GetFixAllProvider() =>
        WellKnownFixAllProviders.BatchFixer;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken);
        if (root == null)
        {
            return;
        }

        var diagnostic = context.Diagnostics[0];
        if (!diagnostic.Properties.TryGetValue(StringLiteralPathAnalyzer.MemberKey, out var member) ||
            member == null)
        {
            return;
        }

        var node = root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true);
        if (node is not LiteralExpressionSyntax literal)
        {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                title: title,
                createChangedDocument: cancel => Fix(context.Document, root, literal, member, cancel),
                equivalenceKey: title),
            diagnostic);
    }

    static async Task<Document> Fix(Document document, SyntaxNode root, LiteralExpressionSyntax literal, string member, Cancel cancel)
    {
        var semanticModel = await document.GetSemanticModelAsync(cancel);
        if (semanticModel == null)
        {
            return document;
        }

        var qualifier = Qualifier(semanticModel, literal.SpanStart);
        var property = SyntaxFactory.ParseExpression($"{qualifier}.{member}");
        return await TypedReplacement.Replace(document, root, literal, property, cancel);
    }

    // The shortest name that reaches the generated class from where the literal is
    static string Qualifier(SemanticModel semanticModel, int position)
    {
        if (BindsToProjectFiles(semanticModel, position, "ProjectFiles"))
        {
            return "ProjectFiles";
        }

        if (BindsToProjectFiles(semanticModel, position, "ProjectFilesGenerator.ProjectFiles"))
        {
            return "ProjectFilesGenerator.ProjectFiles";
        }

        return "global::ProjectFilesGenerator.ProjectFiles";
    }

    static bool BindsToProjectFiles(SemanticModel semanticModel, int position, string name)
    {
        var symbol = semanticModel
            .GetSpeculativeSymbolInfo(position, SyntaxFactory.ParseTypeName(name), SpeculativeBindingOption.BindAsTypeOrNamespace)
            .Symbol;
        return symbol is INamedTypeSymbol
        {
            Name: "ProjectFiles",
            ContainingNamespace:
            {
                Name: "ProjectFilesGenerator",
                ContainingNamespace.IsGlobalNamespace: true
            }
        };
    }
}
