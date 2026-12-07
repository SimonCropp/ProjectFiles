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
        if (index == arguments.Count - 1)
        {
            return ReplaceInvocation(document, root, invocation, arguments[index].Expression, cancel);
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

    // Path.Combine(other, ProjectFiles.ProjectDirectory) becomes ProjectFiles.ProjectDirectory.
    // ProjectDirectory and ProjectFile convert implicitly to string, so the bare property is used
    // where it is converted to string. Anywhere else, such as `var path = ...` or a member access
    // on the result, the bare property would change the type, so .Path keeps it a string.
    static async Task<Document> ReplaceInvocation(Document document, SyntaxNode root, InvocationExpressionSyntax invocation, ExpressionSyntax expression, Cancel cancel)
    {
        var annotation = new SyntaxAnnotation();
        var bare = expression
            .WithTriviaFrom(invocation)
            .WithAdditionalAnnotations(annotation);
        var bareDocument = document.WithSyntaxRoot(root.ReplaceNode(invocation, bare));

        if (await IsString(bareDocument, annotation, cancel))
        {
            return bareDocument;
        }

        var withPath = SyntaxFactory
            .MemberAccessExpression(
                SyntaxKind.SimpleMemberAccessExpression,
                expression.WithoutTrivia(),
                SyntaxFactory.IdentifierName("Path"))
            .WithTriviaFrom(invocation);
        return document.WithSyntaxRoot(root.ReplaceNode(invocation, withPath));
    }

    static async Task<bool> IsString(Document document, SyntaxAnnotation annotation, Cancel cancel)
    {
        var root = await document.GetSyntaxRootAsync(cancel);
        var semanticModel = await document.GetSemanticModelAsync(cancel);
        if (root == null ||
            semanticModel == null)
        {
            return false;
        }

        var node = root.GetAnnotatedNodes(annotation).Single();
        var type = semanticModel.GetTypeInfo(node, cancel).ConvertedType;
        return type?.SpecialType == SpecialType.System_String;
    }
}
