namespace ProjectFiles.CodeFixes;

/// <summary>
/// Replaces Path.Combine(directory, "a", "b") with directory + "a" + "b".
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PathCombineAddOperatorCodeFixProvider))]
[Shared]
public class PathCombineAddOperatorCodeFixProvider : CodeFixProvider
{
    const string title = "Use the + operator";

    public override ImmutableArray<string> FixableDiagnosticIds { get; } =
        [DiagnosticDescriptors.PROJFILES007.Id];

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

        // The innermost node, since an argument wrapping the invocation has the same span
        var node = root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true);
        if (node is not InvocationExpressionSyntax invocation)
        {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                title: title,
                createChangedDocument: cancel => Fix(context.Document, root, invocation, cancel),
                equivalenceKey: title),
            diagnostic);
    }

    static Task<Document> Fix(Document document, SyntaxNode root, InvocationExpressionSyntax invocation, Cancel cancel)
    {
        var arguments = invocation.ArgumentList.Arguments;

        // + is left associative and ProjectDirectory + string gives a ProjectDirectory, so each
        // argument is joined in turn. An argument like `name + ".json"` is parenthesized, since
        // joining name and ".json" as paths would add a separator between them.
        var combined = TypedReplacement.Operand(arguments[0].Expression);
        foreach (var argument in arguments.Skip(1))
        {
            combined = SyntaxFactory.BinaryExpression(
                SyntaxKind.AddExpression,
                combined,
                SyntaxFactory.Token(
                    SyntaxFactory.TriviaList(SyntaxFactory.Space),
                    SyntaxKind.PlusToken,
                    SyntaxFactory.TriviaList(SyntaxFactory.Space)),
                TypedReplacement.Operand(argument.Expression));
        }

        return TypedReplacement.Replace(document, root, invocation, combined, cancel);
    }
}
