using LibraryHub.Api.Authorization;
using LibraryHub.Infrastructure.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace LibraryHub.Api.Extensions;

public static class AuthExtensions
{
    public static IServiceCollection AddLibraryAuth(this IServiceCollection services)
    {
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

        // DAY 3 (R7) - configured from JwtOptions so the issuer/audience/key used to VALIDATE tokens are exactly the ones used to CREATE them.
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearer, jwtOptions) =>
            {
                var jwt = jwtOptions.Value;
                bearer.MapInboundClaims = false;        // keep "sub"/"role" names as they are in the token
                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = "name",
                    RoleClaimType = "role"
                };
            });

        services.AddAuthorization(options =>
        {
            // DAY 3 (R8) - SECURE BY DEFAULT: every endpoint needs a logged-in user unless it says [AllowAnonymous].
            // Forgetting an attribute then leaves an endpoint locked instead of open.
            options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
            options.AddPolicy(Policies.LibrarianOnly, p => p.RequireRole(Roles.Librarian));
            options.AddPolicy(Policies.OwnerOrLibrarian, p => p.RequireAuthenticatedUser().AddRequirements(new LoanOperationRequirement()));
        });
        services.AddSingleton<IAuthorizationHandler, LoanAuthorizationHandler>();
        return services;
    }
}
