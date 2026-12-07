namespace ProjectFiles.CodeFixes;

/// <summary>
/// Removes what is joined before a fully qualified ProjectFiles path:
/// <list type="bullet">
/// <item>Path.Join(other, ProjectFiles.ProjectDirectory, "Config") becomes
/// Path.Join(ProjectFiles.ProjectDirectory, "Config").</item>
/// <item>other + ProjectFiles.ProjectDirectory becomes ProjectFiles.ProjectDirectory.</item>
/// </list>
/// When a string is joined before the path, it may be a label rather than a path
/// ("Project: " + ProjectFiles.ProjectDirectory), so a second fix concatenates the text instead.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(FullyQualifiedJoinCodeFixProvider))]
[Shared]
public class FullyQualifiedJoinCodeFixProvider : CodeFixProvider
{
    const string removeTitle = "Remove what is joined before the fully qualified path";
    const string concatenateTitle = "Concatenate as text";

    public override ImmutableArray<string> FixableDiagnosticIds { get; } =
        [DiagnosticDescriptors.PROJFILES008.Id];

    public override FixAllProvider GetFixAllProvider() =>
        WellKnownFixAllProviders.BatchFixer;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var document = context.Document;
        var cancel = context.CancellationToken;
        var root = await document.GetSyntaxRootAsync(cancel);
        if (root == null)
        {
            return;
        }

        var diagnostic = context.Diagnostics[0];

        // The innermost node, since an argument wrapping the expression has the same span
        var node = root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true);
        if (node is InvocationExpressionSyntax invocation)
        {
            if (!DiscardedArguments.TryGetIndex(diagnostic, invocation, out var index))
            {
                return;
            }

            context.RegisterCodeFix(
                CodeAction.Create(
                    title: removeTitle,
                    createChangedDocument: _ => DiscardedArguments.Remove(document, root, invocation, index, _),
                    equivalenceKey: removeTitle),
                diagnostic);
            return;
        }

        if (node is not BinaryExpressionSyntax binary)
        {
            return;
        }

        // The operator gives the type of the fully qualified property, so it replaces the whole
        // expression without changing the type
        context.RegisterCodeFix(
            CodeAction.Create(
                title: removeTitle,
                createChangedDocument: _ => Task.FromResult(
                    document.WithSyntaxRoot(
                        root.ReplaceNode(binary, binary.Right.WithTriviaFrom(binary)))),
                equivalenceKey: removeTitle),
            diagnostic);

        var semanticModel = await document.GetSemanticModelAsync(cancel);
        if (semanticModel?.GetTypeInfo(binary.Left, cancel).Type?.SpecialType != SpecialType.System_String)
        {
            return;
        }

        // "Project: " + ProjectFiles.ProjectDirectory becomes "Project: " + ProjectFiles.ProjectDirectory.Path
        var path = SyntaxFactory.MemberAccessExpression(
                SyntaxKind.SimpleMemberAccessExpression,
                binary.Right.WithoutTrivia(),
                SyntaxFactory.IdentifierName("Path"))
            .WithTriviaFrom(binary.Right);
        context.RegisterCodeFix(
            CodeAction.Create(
                title: concatenateTitle,
                createChangedDocument: _ => Task.FromResult(
                    document.WithSyntaxRoot(
                        root.ReplaceNode(binary.Right, path))),
                equivalenceKey: concatenateTitle),
            diagnostic);
    }
}
