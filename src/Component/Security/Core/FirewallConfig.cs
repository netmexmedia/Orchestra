using System.Text.RegularExpressions;

namespace Orchestra.Component.Security.Core;

public sealed record FirewallConfig(string Name, Regex Pattern, bool SecurityEnabled = true, bool Stateless = false);