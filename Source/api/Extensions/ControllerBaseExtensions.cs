using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Tanuki.AcademicPerformance.WebAPI.Entities;

namespace Tanuki.AcademicPerformance.WebAPI.Extensions;

public static class ControllerBaseExtensions
{
    extension(ControllerBase instance)
    {
        public async Task<User?> GetAutorizedUser(IQueryable<User> query)
        {
            Claim? claim =
                instance.User.FindFirst(ClaimTypes.NameIdentifier) ??
                instance.User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub) ??
                throw new InvalidOperationException("Токен не имеет привязки к пользователю.");

            uint userId = uint.Parse(claim.Value);

            return await query.FirstOrDefaultAsync(x => x.Id == userId);
        }
    }
}
