namespace StsServiceDesk.Api.Auth;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "sts-servicedesk-demo";

    public string Audience { get; set; } = "sts-servicedesk-demo";

    public string SigningKey { get; set; } = DevJwt.PlaceholderSigningKey;

    /// <summary>Eight hours, so a 30-minute interview does not expire the token.</summary>
    public int LifetimeMinutes { get; set; } = 480;
}
