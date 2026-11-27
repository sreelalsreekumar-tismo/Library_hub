using LibraryHub.Application.Abstractions;
using LibraryHub.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace LibraryHub.Infrastructure.Authentication;

// DAY 3 (R7) - wraps ASP.NET Identity's PasswordHasher (PBKDF2 with a random salt per password). We never write our own crypto.
public sealed class PasswordHasher : IPasswordHasher
{
    private readonly PasswordHasher<Member> _inner = new();

    public string Hash(Member member, string password) => _inner.HashPassword(member, password);

    public bool Verify(Member member, string password)
    {
        // Members created without a password (empty hash) can never log in.
        if (string.IsNullOrEmpty(member.PasswordHash)) return false;
        return _inner.VerifyHashedPassword(member, member.PasswordHash, password) != PasswordVerificationResult.Failed;
    }
}
