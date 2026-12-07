namespace ProjectFiles.CodeFixes;

/// <summary>
/// Replaces a Path.Combine call, which returns a string, with an expression whose type is
/// ProjectDirectory or ProjectFile. Both convert implicitly to string, so the expression is used
/// as is where its value is converted to string. Anywhere else the new type could stop the code
/// compiling, or change what it does (a ProjectDirectory + string joins paths, where a
/// string + string concatenates), so .Path is appended to keep it a string.
/// </summary>
static class TypedReplacement
{
    public static async Task<Document> Replace(Document document, SyntaxNode root, ExpressionSyntax original, ExpressionSyntax replacement, Cancel cancel)
    {
        replacement = replacement.WithoutTrivia();

        var annotation = new SyntaxAnnotation();
        var typed = ForParent(replacement, original)
            .WithTriviaFrom(original)
            .WithAdditionalAnnotations(annotation);
        var typedDocument = document.WithSyntaxRoot(root.ReplaceNode(original, typed));
        if (await IsUsedAsString(typedDocument, annotation, cancel))
        {
            return typedDocument;
        }

        var withPath = SyntaxFactory
            .MemberAccessExpression(
                SyntaxKind.SimpleMemberAccessExpression,
                Operand(replacement),
                SyntaxFactory.IdentifierName("Path"))
            .WithTriviaFrom(original);
        return document.WithSyntaxRoot(root.ReplaceNode(original, withPath));
    }

    /// <summary>
    /// Wraps an expression in parentheses unless it binds at least as tightly as a member access.
    /// </summary>
    public static ExpressionSyntax Operand(ExpressionSyntax expression)
    {
        expression = expression.WithoutTrivia();
        if (expression is
            LiteralExpressionSyntax or
            IdentifierNameSyntax or
            MemberAccessExpressionSyntax or
            InvocationExpressionSyntax or
            ElementAccessExpressionSyntax or
            InterpolatedStringExpressionSyntax or
            ParenthesizedExpressionSyntax)
        {
            return expression;
        }

        return SyntaxFactory.ParenthesizedExpression(expression);
    }

    // The replacement stands where an invocation stood, so it needs parentheses unless the
    // parent takes any expression. Those parents are the ones that convert to string.
    static ExpressionSyntax ForParent(ExpressionSyntax replacement, ExpressionSyntax original)
    {
        if (original.Parent is
            ArgumentSyntax or
            EqualsValueClauseSyntax or
            ReturnStatementSyntax or
            ArrowExpressionClauseSyntax or
            ParenthesizedExpressionSyntax)
        {
            return replacement;
        }

        if (original.Parent is AssignmentExpressionSyntax assignment &&
            assignment.Right == original)
        {
            return replacement;
        }

        return Operand(replacement);
    }

    static async Task<bool> IsUsedAsString(Document document, SyntaxAnnotation annotation, Cancel cancel)
    {
        var root = await document.GetSyntaxRootAsync(cancel);
        var semanticModel = await document.GetSemanticModelAsync(cancel);
        if (root == null ||
            semanticModel == null)
        {
            return false;
        }

        var node = root.GetAnnotatedNodes(annotation).Single();
        if (IsString(semanticModel.GetTypeInfo(node, cancel).ConvertedType))
        {
            return true;
        }

        // `var path = ...` makes path the new type, which is fine when every use of path
        // converts it to string
        if (node.Parent is not EqualsValueClauseSyntax
            {
                Parent: VariableDeclaratorSyntax
                {
                    Parent: VariableDeclarationSyntax
                    {
                        Type.IsVar: true,
                        Variables.Count: 1,
                        Parent: LocalDeclarationStatementSyntax statement
                    }
                } declarator
            } ||
            semanticModel.GetDeclaredSymbol(declarator, cancel) is not ILocalSymbol local)
        {
            return false;
        }

        // A local in a top level statement is in scope for the statements after it
        var scope = statement.Parent!;
        if (scope is GlobalStatementSyntax)
        {
            scope = scope.Parent!;
        }

        foreach (var identifier in scope.DescendantNodes().OfType<IdentifierNameSyntax>())
        {
            if (identifier.Identifier.ValueText != local.Name ||
                !SymbolEqualityComparer.Default.Equals(semanticModel.GetSymbolInfo(identifier, cancel).Symbol, local))
            {
                continue;
            }

            if (!IsString(semanticModel.GetTypeInfo(identifier, cancel).ConvertedType))
            {
                return false;
            }
        }

        return true;
    }

    static bool IsString(ITypeSymbol? type) =>
        type?.SpecialType == SpecialType.System_String;
}
