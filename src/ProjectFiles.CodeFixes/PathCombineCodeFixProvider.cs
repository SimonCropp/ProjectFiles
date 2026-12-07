namespace ProjectFiles.CodeFixes;

/// <summary>
/// Removes the Path.Combine arguments that come before a fully qualified ProjectFiles path.
/// When the fully qualified path is the last argument, the whole call is replaced by it.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PathCombineCodeFixProvider))]
[Shared]
public class PathCombineCodeFixProvider : CodeFixProvider
{
    const string title = "Remove the arguments Path.Combine discards";

    public override ImmutableArray<string> FixableDiagnosticIds { get; } =
        [DiagnosticDescriptors.PROJFILES006.Id];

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
        if (node is not InvocationExpressionSyntax invocation ||
            !DiscardedArguments.TryGetIndex(diagnostic, invocation, out var index))
        {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                title: title,
                createChangedDocument: cancel => DiscardedArguments.Remove(context.Document, root, invocation, index, cancel),
                equivalenceKey: title),
            diagnostic);
    }
}
