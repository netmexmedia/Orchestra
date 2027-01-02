namespace Orchestra.Component.Security.Authentication.Token;

public sealed class NullToken(string firewallName = "main")
    : AbstractToken(null, firewallName, [])
{
    public override bool IsAuthenticated => false;
}