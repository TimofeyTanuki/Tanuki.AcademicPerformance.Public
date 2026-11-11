using System.ComponentModel.DataAnnotations;

namespace Tanuki.AcademicPerformance.WebAPI.Models.Controllers.Subjects;

public sealed record CreateSubjectRequest
{
    [Required, StringLength(128, MinimumLength = 1)]
    public required string Name { get; init; }
}

public sealed record UpdateSubjectRequest
{
    [Required, StringLength(128, MinimumLength = 1)]
    public required string Name { get; init; }
}

public sealed record AssignTeacherRequest
{
    [Required]
    public required uint TeacherId { get; init; }
}

public sealed record AssignUserSubjectRequest
{
    [Required]
    public required uint UserId { get; init; }
}

public sealed record UserSummaryResponse
{
    public required uint Id { get; init; }
    public required string Login { get; init; }
    public string? FirstName { get; init; }
    public string? LastName { get; init; }
    public required string Role { get; init; }
}

public sealed record SubjectResponse
{
    public required uint Id { get; init; }
    public string? Name { get; init; }
    public List<UserSummaryResponse> Teachers { get; init; } = [];
    public List<UserSummaryResponse> Students { get; init; } = [];
}

public sealed record TeacherSummaryResponse
{
    public required uint Id { get; init; }
    public required string Login { get; init; }
    public string? FirstName { get; init; }
    public string? LastName { get; init; }
}
