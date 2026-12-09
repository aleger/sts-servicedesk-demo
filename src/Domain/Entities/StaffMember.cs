namespace StsServiceDesk.Domain.Entities;

public sealed class StaffMember
{
    public Guid Id { get; set; }

    public string Email { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public UserRole Role { get; set; }

    /// <summary>PBKDF2 hash. The demo password is never stored as plaintext.</summary>
    public string PasswordHash { get; set; } = string.Empty;
}
