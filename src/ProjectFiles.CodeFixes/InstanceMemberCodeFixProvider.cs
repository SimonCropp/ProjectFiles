namespace ProjectFiles.CodeFixes;

/// <summary>
/// Replaces a System.IO call with the ProjectFile or ProjectDirectory member that does the same:
/// File.ReadAllText(file, encoding) becomes file.ReadAllText(encoding), and
/// new FileInfo(file) becomes file.Info. The member has the same type as the call, so nothing
/// else changes.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(InstanceMemberCodeFixProvider))]
[Shared]
public class InstanceMemberCodeFixProvider : CodeFixProvider
{
    const string title = "Use the member";

    public override ImmutableArray<string> FixableDiagnosticIds { get; } =
        [DiagnosticDescriptors.PROJFILES010.Id];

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
        if (!diagnostic.Properties.TryGetValue(InstanceMemberAnalyzer.MemberKey, out var member) ||
            member == null ||
            !diagnostic.Properties.TryGetValue(InstanceMemberAnalyzer.IsPropertyKey, out var isProperty))
        {
            return;
        }

        // The innermost node, since an argument wrapping the call has the same span
        var node = root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true);
        var argumentList = node switch
        {
            InvocationExpressionSyntax invocation => invocation.ArgumentList,
            BaseObjectCreationExpressionSyntax creation => creation.ArgumentList,
            _ => null
        };
        if (argumentList is not {Arguments.Count: > 0})
        {
            return;
        }

        var replacement = Replacement(argumentList, member, isProperty == "true")
            .WithTriviaFrom(node);
        context.RegisterCodeFix(
            CodeAction.Create(
                title: title,
                createChangedDocument: _ => Task.FromResult(context.Document.WithSyntaxRoot(root.ReplaceNode(node, replacement))),
                equivalenceKey: title),
            diagnostic);
    }

    static ExpressionSyntax Replacement(ArgumentListSyntax argumentList, string member, bool isProperty)
    {
        var arguments = argumentList.Arguments;
        var memberAccess = SyntaxFactory.MemberAccessExpression(
            SyntaxKind.SimpleMemberAccessExpression,
            TypedReplacement.Operand(arguments[0].Expression),
            SyntaxFactory.IdentifierName(member));
        if (isProperty)
        {
            return memberAccess;
        }

        // The first argument becomes the receiver, so it and the separator after it are removed
        var kept = SyntaxFactory.SeparatedList(
            arguments.Skip(1),
            arguments.GetSeparators().Skip(1));
        if (kept.Count > 0)
        {
            kept = kept.Replace(kept[0], kept[0].WithLeadingTrivia(arguments[0].GetLeadingTrivia()));
        }

        return SyntaxFactory.InvocationExpression(memberAccess, argumentList.WithArguments(kept));
    }
}
