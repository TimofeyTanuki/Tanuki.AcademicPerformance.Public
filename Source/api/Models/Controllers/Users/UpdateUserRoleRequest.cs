using System.ComponentModel.DataAnnotations;
using Tanuki.AcademicPerformance.WebAPI.Entities;

namespace Tanuki.AcademicPerformance.WebAPI.Models.Controllers.Users;

public sealed record UpdateUserRoleRequest
{
    [Required]
    public UserRole Role { get; init; }
}
