using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tanuki.AcademicPerformance.WebAPI.Data;
using Tanuki.AcademicPerformance.WebAPI.Entities;
using Tanuki.AcademicPerformance.WebAPI.Extensions;
using Tanuki.AcademicPerformance.WebAPI.Models.Controllers.Support;

namespace Tanuki.AcademicPerformance.WebAPI.Controllers;

[ApiController, Route("api/support"), Authorize]
public sealed class Support(
    DatabaseContext databaseContext
) : ControllerBase
{
    [HttpPost("chat")]
    public async Task<IActionResult> Chat([FromBody] SupportChatRequest request)
    {
        if (request is null)
            return BadRequest();

        User? user = await this.GetAutorizedUser(databaseContext.Users);

        if (user is null)
            return Unauthorized();

        return StatusCode(StatusCodes.Status501NotImplemented);
    }
}
