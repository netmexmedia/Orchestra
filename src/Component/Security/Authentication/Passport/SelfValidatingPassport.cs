namespace Orchestra.Component.Security.Authentication.Passport;

public sealed class SelfValidatingPassport(UserBadge userBadge, params IPassportBadge[] badges)
    : Passport(userBadge, badges);