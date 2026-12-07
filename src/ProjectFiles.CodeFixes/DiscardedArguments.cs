namespace ProjectFiles.CodeFixes;

/// <summary>
/// Removes the arguments of a Path.Combine or Path.Join call that come before a fully qualified
/// ProjectFiles path. When the fully qualified path is the last argument, the whole call is
/// replaced by it.
/// </summary>
static class DiscardedArguments
{
    // The index of the fully qualified argument, which the analyzer passes in the diagnostic
    public static bool TryGetIndex(Diagnostic diagnostic, InvocationExpressionSyntax invocation, out int index)
    {
        index = 0;
        return diagnostic.Properties.TryGetValue(PathCombineAnalyzer.ArgumentIndexKey, out var value) &&
               int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out index) &&
               index < invocation.ArgumentList.Arguments.Count;
    }

    public static Task<Document> Remove(Document document, SyntaxNode root, InvocationExpressionSyntax invocation, int index, Cancel cancel)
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
