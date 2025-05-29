using System;
using System.Linq;
using System.Security.Claims;

namespace GsHoangAnh.Api
{
    public static class ClaimsPrincipalExtensions
    {
        public static int GetUserId(this ClaimsPrincipal user)
        {
            var id = user.Claims
                .Where(c => c.Type == ClaimTypes.NameIdentifier)
                .Select(c => c.Value).FirstOrDefault();

            return Convert.ToInt32(id);
        }

        public static string GetUserName(this ClaimsPrincipal user)
        {
            return user.Claims
                 .Where(c => c.Type == ClaimTypes.Name)
                 .Select(c => c.Value).FirstOrDefault();
        }
    }
}