using System.Security.Claims;

namespace TestSchool.Extensions
{
    public static class PrincipalExtensions
    {
        public static long AccountId(this ClaimsPrincipal user) => long.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!, System.Globalization.CultureInfo.InvariantCulture);
    }
}
