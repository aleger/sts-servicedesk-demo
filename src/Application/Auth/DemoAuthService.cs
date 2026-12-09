using Microsoft.EntityFrameworkCore;
using StsServiceDesk.Application.Abstractions;
using StsServiceDesk.Application.Exceptions;
using StsServiceDesk.Application.Security;

namespace StsServiceDesk.Application.Auth;

public sealed class DemoAuthService : IDemoAuthService
{
    // Hashed once so a missing email takes about as long as a wrong password.
    private static readonly string DummyHash = Pbkdf2PasswordHasher.Hash("not-a-real-account");

    private readonly IAppDbContext _db;
    private readonly IDemoTokenIssuer _tokens;

    public DemoAuthService(IAppDbContext db, IDemoTokenIssuer tokens)
    {
        _db = db;
        _tokens = tokens;
    }

    public async Task<DemoLoginResult> SignInAsync(string email, string password, CancellationToken cancellationToken)
    {
        var normalized = email.Trim().ToLowerInvariant();
        var staff = await _db.StaffMembers
            .AsNoTracking()
            .FirstOrDefaultAsync(member => member.Email == normalized, cancellationToken);

        var hash = staff?.PasswordHash ?? DummyHash;
        var passwordMatches = Pbkdf2PasswordHasher.Verify(password, hash);
        if (staff is null || !passwordMatches)
        {
            throw new UnauthorizedAppException("The email or password is not recognized.");
        }

        var profile = new StaffProfile(staff.Id, staff.Email, staff.DisplayName, staff.Role);
        var token = _tokens.Issue(profile);
        var user = new CurrentUserDto(staff.Id, staff.Email, staff.DisplayName, staff.Role);
        return new DemoLoginResult(token.AccessToken, token.ExpiresAt, user);
    }
}
