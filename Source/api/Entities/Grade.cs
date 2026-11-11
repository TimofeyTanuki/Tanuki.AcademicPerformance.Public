using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using IndexAttribute = Microsoft.EntityFrameworkCore.IndexAttribute;

namespace Tanuki.AcademicPerformance.WebAPI.Entities;

[Table("grades"), Index(nameof(StudentId), nameof(LessonId), IsUnique = true)]
public sealed class Grade
{
    [Column("lesson_id"), ForeignKey(nameof(Lesson)), Required]
    public ulong LessonId { get; set; }

    [Column("student_id"), ForeignKey(nameof(Student)), Required]
    public uint StudentId { get; set; }

    [Column("value"), Required]
    public byte Value { get; set; }

    public Lesson Lesson { get; set; } = null!;
    public User Student { get; set; } = null!;
}
