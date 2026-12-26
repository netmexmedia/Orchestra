using System.Text.RegularExpressions;

namespace Orchestra.Component.Security.Core;

public sealed record AccessControlRule(Regex PathPattern, IReadOnlyList<string> Roles);