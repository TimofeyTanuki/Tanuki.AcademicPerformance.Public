using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using IndexAttribute = Microsoft.EntityFrameworkCore.IndexAttribute;

namespace Tanuki.AcademicPerformance.WebAPI.Entities;

public enum UserRole : byte
{
    Student = 0,
    Teacher = 1,
    Administrator = 2
}

[Table("users"), PrimaryKey(nameof(Id)), Index(nameof(Login), IsUnique = true)]
public sealed class User
{
    [Column("id"), Required, Key]
    public uint Id { get; set; }

    [Column("login"), Required, StringLength(64)]
    public string Login { get; set; } = null!;

    [Column("first_name"), StringLength(32)]
    public string? FirstName { get; set; }

    [Column("last_name"), StringLength(32)]
    public string? LastName { get; set; }

    [Column("role"), Required]
    public UserRole Role { get; set; } = UserRole.Student;

    [Column("created_at"), Required]
    public DateTime CreatedAt { get; set; }

    public ICollection<Authentication> AuthorizationTokens { get; set; } = [];
    public ICollection<AssignedSubject> AssignedSubjects { get; set; } = [];
    public ICollection<Grade> Grades { get; set; } = [];
    public ICollection<Retake> Retakes { get; set; } = [];
    public ICollection<SupportChatMessage> SupportChatMessages { get; set; } = [];
}
