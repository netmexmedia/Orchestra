using System.Text.RegularExpressions;
using Orchestra.Component.Security.Core;
using Orchestra.Contracts.ExpressionLanguage;
using Orchestra.Contracts.Security;

namespace Orchestra.Component.Security.Authorization;

public sealed partial class ExpressionVoter(
    IExpressionLanguage expressionLanguage,
    RoleHierarchy? hierarchy = null) : IVoter
{
    [GeneratedRegex(@"\b(user|subject|roles|is_authenticated)\b", RegexOptions.CultureInvariant)]
    private static partial Regex VariableIdentifierRegex();

    public VoteResult Vote(IUser? user, object? subject, IEnumerable<string> attributes)
    {
        var result = VoteResult.Abstain;

        foreach (var attribute in attributes)
        {
            if (!LooksLikeExpression(attribute))
                continue;

            result = VoteResult.Denied;

            var effectiveRoles = user is null
                ? []
                : hierarchy is not null
                    ? hierarchy.GetReachableRoles(user.Roles).ToList()
                    : user.Roles.ToList();

            var variables = new Dictionary<string, object?>
            {
                ["user"] = user,
                ["subject"] = subject,
                ["roles"] = effectiveRoles,
                ["is_authenticated"] = user is not null
            };

            if (expressionLanguage.Evaluate(attribute, variables) is true)
                return VoteResult.Granted;
        }

        return result;
    }

    private static bool LooksLikeExpression(string attribute)
    {
        if (attribute.StartsWith(SecurityKeys.RolePrefix, StringComparison.OrdinalIgnoreCase)
            || string.Equals(attribute, SecurityKeys.PublicAccess, StringComparison.OrdinalIgnoreCase)
            || string.Equals(attribute, SecurityKeys.IsAuthenticatedFully, StringComparison.OrdinalIgnoreCase)
            || string.Equals(attribute, SecurityKeys.IsAuthenticatedRemembered, StringComparison.OrdinalIgnoreCase)
            || string.Equals(attribute, SecurityKeys.IsAuthenticated, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return attribute.Contains('(')
               || attribute.Contains("==")
               || attribute.Contains("!=")
               || attribute.Contains("&&")
               || attribute.Contains("||")
               || attribute.Contains(" and ", StringComparison.OrdinalIgnoreCase)
               || attribute.Contains(" or ", StringComparison.OrdinalIgnoreCase)
               || VariableIdentifierRegex().IsMatch(attribute);
    }
}
