using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using StsServiceDesk.Application.Abstractions;

namespace StsServiceDesk.Api.Auth;

/// <summary>
/// Transient: signing a token holds no request state. The dependencies here are
/// options and the clock, both singletons. The captive-dependency mistake would be
/// registering DemoAuthService as a singleton, because that service takes the scoped DbContext.
/// </summary>
public sealed class JwtDemoTokenIssuer : IDemoTokenIssuer
{
    private readonly JwtOptions _options;
    private readonly TimeProvider _clock;

    public JwtDemoTokenIssuer(IOptions<JwtOptions> options, TimeProvider clock)
    {
        _options = options.Value;
        _clock = clock;
    }

    public DemoToken Issue(StaffProfile staff)
    {
        var now = _clock.GetUtcNow();
        var expires = now.AddMinutes(_options.LifetimeMinutes);
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims:
            [
                new Claim("sub", staff.Id.ToString()),
                new Claim("email", staff.Email),
                new Claim("name", staff.DisplayName),
                new Claim("role", staff.Role.ToString()),
            ],
            notBefore: now.UtcDateTime,
            expires: expires.UtcDateTime,
            signingCredentials: credentials);

        return new DemoToken(new JwtSecurityTokenHandler().WriteToken(token), expires);
    }
}
