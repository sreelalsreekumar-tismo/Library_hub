using System.Text;
using LibraryHub.Application.Abstractions;
using LibraryHub.Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace LibraryHub.Infrastructure.Authentication;

public sealed class JwtTokenGenerator(IOptions<JwtOptions> options, TimeProvider timeProvider) : ITokenGenerator
{
    public AccessToken Generate(Member member)
    {
        var jwt = options.Value;
        var expires = timeProvider.GetUtcNow().UtcDateTime.AddMinutes(jwt.ExpiryMinutes);

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = jwt.Issuer,
            Audience = jwt.Audience,
            Expires = expires,
            // DAY 3 (R7) - claims: sub (member id), email, name, role. The API reads "sub" as the current member id and "role" for policies.
            Claims = new Dictionary<string, object>
            {
                ["sub"] = member.Id.ToString(),
                ["email"] = member.Email,
                ["name"] = member.Name,
                ["role"] = member.Role.ToString()
            },
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)), SecurityAlgorithms.HmacSha256)
        };

        return new AccessToken(new JsonWebTokenHandler().CreateToken(descriptor), expires);
    }
}
