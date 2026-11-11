using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tanuki.AcademicPerformance.WebAPI.Data;
using Tanuki.AcademicPerformance.WebAPI.Entities;
using Tanuki.AcademicPerformance.WebAPI.Extensions;
using Tanuki.AcademicPerformance.WebAPI.Models.Controllers.Users;

namespace Tanuki.AcademicPerformance.WebAPI.Controllers;

[ApiController, Route("api/users"), Authorize]
public sealed class Users(DatabaseContext databaseContext) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAllUsers([FromQuery] UserRole? role = null)
    {
        User? currentUser = await this.GetAutorizedUser(databaseContext.Users.AsNoTracking());

        if (currentUser is null)
            return Unauthorized();

        if (currentUser.Role != UserRole.Administrator)
            return Forbid();

        IQueryable<User> query = databaseContext.Users.AsNoTracking();

        if (role.HasValue)
            query = query.Where(x => x.Role == role.Value);

        List<UserResponse> users = await query
            .OrderBy(x => x.Id)
            .Select(x => new UserResponse
            {
                Id = x.Id,
                Login = x.Login,
                FirstName = x.FirstName,
                LastName = x.LastName,
                Role = x.Role.ToString(),
                CreatedAt = x.CreatedAt
            })
            .ToListAsync();

        return Ok(users);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetUserById([FromRoute] uint id)
    {
        User? currentUser = await this.GetAutorizedUser(databaseContext.Users.AsNoTracking());

        if (currentUser is null)
            return Unauthorized();

        if (currentUser.Role != UserRole.Administrator && currentUser.Id != id)
            return Forbid();

        User? user = await databaseContext.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);

        if (user is null)
            return NotFound(new { error = "Пользователь не найден." });

        return Ok(new UserResponse
        {
            Id = user.Id,
            Login = user.Login,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Role = user.Role.ToString(),
            CreatedAt = user.CreatedAt
        });
    }

    [HttpPatch("{id:int}/role")]
    public async Task<IActionResult> UpdateRole([FromRoute] uint id, [FromBody] UpdateUserRoleRequest request)
    {
        User? currentUser = await this.GetAutorizedUser(databaseContext.Users.AsNoTracking());

        if (currentUser is null)
            return Unauthorized();

        if (currentUser.Role != UserRole.Administrator)
            return Forbid();

        User? targetUser = await databaseContext.Users.FirstOrDefaultAsync(x => x.Id == id);

        if (targetUser is null)
            return NotFound(new { error = "Пользователь не найден." });

        if (currentUser.Id == targetUser.Id && request.Role != UserRole.Administrator)
        {
            int adminCount = await databaseContext.Users.CountAsync(x => x.Role == UserRole.Administrator);
            if (adminCount <= 1)
                return BadRequest(new { error = "Невозможно снять роль администратора с единственного администратора в системе." });
        }

        targetUser.Role = request.Role;
        await databaseContext.SaveChangesAsync();

        return Ok(new UserResponse
        {
            Id = targetUser.Id,
            Login = targetUser.Login,
            FirstName = targetUser.FirstName,
            LastName = targetUser.LastName,
            Role = targetUser.Role.ToString(),
            CreatedAt = targetUser.CreatedAt
        });
    }
}
