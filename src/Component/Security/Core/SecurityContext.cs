using Orchestra.Component.Security.Authentication.Token;
using Orchestra.Component.Security.Authorization;
using Orchestra.Contracts.Security;
using Orchestra.Contracts.Service;

namespace Orchestra.Component.Security.Core;

public sealed class SecurityContext : ISecurity, IResettable
{
    private sealed class AmbientState
    {
        public IToken? Token { get; set; }
    }

    private readonly RoleHierarchy? _hierarchy;
    private readonly AccessDecisionManager? _decisionManager;
    private readonly AsyncLocal<AmbientState> _state = new();

    public SecurityContext(
        RoleHierarchy? hierarchy = null,
        AccessDecisionManager? decisionManager = null)
    {
        _hierarchy = hierarchy;
        _decisionManager = decisionManager;
        _state.Value = new AmbientState();
    }

    private AmbientState CurrentState
    {
        get
        {
            var state = _state.Value;
            if (state is null)
            {
                state = new AmbientState();
                _state.Value = state;
            }

            return state;
        }
    }

    public IToken? Token
    {
        get => _state.Value?.Token;
        set => CurrentState.Token = value;
    }

    public IUser? User
    {
        get => Token?.User;
        set
        {
            if (value is null)
            {
                Token = null;
                return;
            }

            if (Token is not null && ReferenceEquals(Token.User, value))
                return;

            Token = new PostAuthenticationToken(value, "main", value.Roles);
        }
    }

    public IUser? CurrentUser
    {
        get => User;
        set => User = value;
    }

    public bool IsGranted(string attribute, object? subject = null)
    {
        if (_decisionManager is not null)
            return _decisionManager.Decide(User, [attribute], subject, Token);

        if (string.Equals(attribute, SecurityKeys.PublicAccess, StringComparison.OrdinalIgnoreCase))
            return true;

        if (User is null)
            return false;

        if (string.Equals(attribute, SecurityKeys.IsAuthenticatedFully, StringComparison.OrdinalIgnoreCase))
            return Token is not RememberMeToken;

        if (string.Equals(attribute, SecurityKeys.IsAuthenticatedRemembered, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(attribute, SecurityKeys.IsAuthenticated, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (_hierarchy is not null)
            return _hierarchy.GetReachableRoles(User.Roles).Contains(attribute);

        return User.Roles.Contains(attribute, StringComparer.OrdinalIgnoreCase);
    }

    public void Reset()
    {
        _state.Value = new AmbientState();
    }
}
