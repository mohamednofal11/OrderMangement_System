using System.Security.Claims;
using Order_Management_System.Exceptions;

namespace Order_Management_System.Security
{
    public static class ClaimsPrincipalExtensions
    {
        public static string GetRequiredUserId(this ClaimsPrincipal user)
        {
            var id = user.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(id))
                throw new ForbiddenException("The token does not identify a user.");
            return id;
        }

        public static bool IsAdmin(this ClaimsPrincipal user) => user.IsInRole(RoleNames.Admin);
    }
}
