using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Neemle.LinqLite.Tools;

internal static class DecisionKinds
{
    private static readonly Dictionary<SyntaxKind, string> Labels = new()
    {
        [SyntaxKind.IfStatement] = "if",
        [SyntaxKind.ForStatement] = "for",
        [SyntaxKind.ForEachStatement] = "foreach",
        [SyntaxKind.ForEachVariableStatement] = "foreach",
        [SyntaxKind.WhileStatement] = "while",
        [SyntaxKind.DoStatement] = "do",
        [SyntaxKind.CatchClause] = "catch",
        [SyntaxKind.ConditionalExpression] = "?:",
        [SyntaxKind.SwitchExpressionArm] = "arm",
        [SyntaxKind.CaseSwitchLabel] = "case",
        [SyntaxKind.CasePatternSwitchLabel] = "case",
        [SyntaxKind.WhenClause] = "when",
        [SyntaxKind.CatchFilterClause] = "when",
        [SyntaxKind.LogicalAndExpression] = "&&",
        [SyntaxKind.LogicalOrExpression] = "||",
        [SyntaxKind.OrPattern] = "or",
        [SyntaxKind.AndPattern] = "and",
        [SyntaxKind.CoalesceExpression] = "??",
        [SyntaxKind.CoalesceAssignmentExpression] = "??=",
        [SyntaxKind.ConditionalAccessExpression] = "?.",
    };

    public static DecisionPoint? Of(SyntaxNode node)
    {
        if (!Labels.TryGetValue(node.Kind(), out var label) || IsCatchAll(node))
        {
            return null;
        }

        var line = Token(node).GetLocation().GetLineSpan().StartLinePosition.Line + 1;
        return new DecisionPoint(label, line);
    }

    private static bool IsCatchAll(SyntaxNode node)
    {
        return node switch
        {
            SwitchExpressionArmSyntax arm => arm.WhenClause is null && MatchesAll(arm.Pattern),
            CasePatternSwitchLabelSyntax label => label.WhenClause is null && MatchesAll(label.Pattern),
            _ => false,
        };
    }

    private static bool MatchesAll(PatternSyntax pattern)
    {
        return pattern is DiscardPatternSyntax or VarPatternSyntax { Designation: DiscardDesignationSyntax };
    }

    public static SyntaxToken Token(SyntaxNode node)
    {
        return node switch
        {
            BinaryExpressionSyntax binary => binary.OperatorToken,
            BinaryPatternSyntax pattern => pattern.OperatorToken,
            AssignmentExpressionSyntax assignment => assignment.OperatorToken,
            ConditionalExpressionSyntax conditional => conditional.QuestionToken,
            ConditionalAccessExpressionSyntax access => access.OperatorToken,
            _ => node.GetFirstToken(),
        };
    }
}
