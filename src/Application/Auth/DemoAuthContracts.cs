namespace StsServiceDesk.Application.Auth;

public sealed class DemoLoginRequest
{
    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.MaxLength(200)]
    public string Email { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.MaxLength(200)]
    public string Password { get; set; } = string.Empty;
}

public sealed record CurrentUserDto(Guid Id, string Email, string DisplayName, UserRole Role);

public sealed record DemoLoginResult(string AccessToken, DateTimeOffset ExpiresAt, CurrentUserDto User);

public interface IDemoAuthService
{
    Task<DemoLoginResult> SignInAsync(string email, string password, CancellationToken cancellationToken);
}
