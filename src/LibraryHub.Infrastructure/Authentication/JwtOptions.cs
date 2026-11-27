using System.ComponentModel.DataAnnotations;

namespace LibraryHub.Infrastructure.Authentication;

// DAY 3 (R7) - bound from the "Jwt" section and validated at startup. SigningKey must be >= 32 characters (HS256 needs a 256-bit key).
// The REAL key must come from user secrets / environment variable (Jwt__SigningKey), never from a committed file in production.
public class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required] public string Issuer { get; set; } = string.Empty;
    [Required] public string Audience { get; set; } = string.Empty;
    [Required, MinLength(32)] public string SigningKey { get; set; } = string.Empty;
    [Range(1, 1440)] public int ExpiryMinutes { get; set; } = 60;
}
