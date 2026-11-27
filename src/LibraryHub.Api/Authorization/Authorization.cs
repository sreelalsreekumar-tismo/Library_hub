using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

namespace LibraryHub.Api.Authorization;

public static class Policies
{
    // DAY 3 (R8) - role based: only users whose "role" claim is Librarian.
    public const string LibrarianOnly = "LibrarianOnly";

    // DAY 3 (R8) - resource based: the owner of the resource OR a Librarian.
    public const string OwnerOrLibrarian = "OwnerOrLibrarian";
}

public static class Roles
{
    public const string Librarian = "Librarian";
}

public static class CurrentUser
{
    // DAY 3 (R7) - MapInboundClaims = false, so the token's "sub" claim keeps its name and holds the member id.
    public static int? MemberId(this ClaimsPrincipal user)
        => int.TryParse(user.FindFirstValue("sub"), out var id) ? id : null;

    public static bool IsLibrarian(this ClaimsPrincipal user) => user.IsInRole(Roles.Librarian);
}

/// <summary>The resource being protected: "something that belongs to this member" (a loan, a member's loan list, a borrow request).</summary>
public record MemberResource(int MemberId);

public class LoanOperationRequirement : IAuthorizationRequirement;

// DAY 3 (R8) - why a handler and not just a role/policy: the rule depends on DATA ("is loan.MemberId the caller?"),
// which a role cannot know. The controller loads the resource first and then asks IAuthorizationService.
public class LoanAuthorizationHandler : AuthorizationHandler<LoanOperationRequirement, MemberResource>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context, LoanOperationRequirement requirement, MemberResource resource)
    {
        if (context.User.IsLibrarian() || context.User.MemberId() == resource.MemberId)
            context.Succeed(requirement);
        return Task.CompletedTask;
    }
}
