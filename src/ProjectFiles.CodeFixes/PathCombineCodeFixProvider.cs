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
        if (!diagnostic.Properties.TryGetValue(PathCombineAnalyzer.ArgumentIndexKey, out var value) ||
            !int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var index))
        {
            return;
        }

        // The innermost node, since an argument wrapping the invocation has the same span
        var node = root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true);
        if (node is not InvocationExpressionSyntax invocation ||
            index >= invocation.ArgumentList.Arguments.Count)
        {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                title: title,
                createChangedDocument: cancel => Fix(context.Document, root, invocation, index, cancel),
                equivalenceKey: title),
            diagnostic);
    }

    static Task<Document> Fix(Document document, SyntaxNode root, InvocationExpressionSyntax invocation, int index, Cancel cancel)
    {
        var arguments = invocation.ArgumentList.Arguments;
        // Path.Combine(other, ProjectFiles.ProjectDirectory) becomes ProjectFiles.ProjectDirectory
        if (index == arguments.Count - 1)
        {
            return TypedReplacement.Replace(document, root, invocation, arguments[index].Expression, cancel);
        }

        // Path.Combine(other, ProjectFiles.ProjectDirectory, "Config") becomes
        // Path.Combine(ProjectFiles.ProjectDirectory, "Config")
        var kept = SyntaxFactory.SeparatedList(
            arguments.Skip(index),
            arguments.GetSeparators().Skip(index));
        kept = kept.Replace(kept[0], kept[0].WithLeadingTrivia(arguments[0].GetLeadingTrivia()));

        var newInvocation = invocation.WithArgumentList(invocation.ArgumentList.WithArguments(kept));
        return Task.FromResult(document.WithSyntaxRoot(root.ReplaceNode(invocation, newInvocation)));
    }
}
