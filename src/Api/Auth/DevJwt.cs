namespace StsServiceDesk.Api.Auth;

public static class DevJwt
{
    /// <summary>
    /// Matches Jwt:SigningKey in appsettings.json. Obvious on purpose.
    /// Outside Development the process refuses to serve HTTP with this value.
    /// </summary>
    public const string PlaceholderSigningKey = "DEV-ONLY-NOT-A-SECRET-do-not-use-outside-local";
}
