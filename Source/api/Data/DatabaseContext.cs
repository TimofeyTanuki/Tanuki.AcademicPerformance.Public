using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Tanuki.AcademicPerformance.WebAPI.Entities;

namespace Tanuki.AcademicPerformance.WebAPI.Data;

public class DatabaseContext(
    DbContextOptions<DatabaseContext> dbContextOptions,
    Providers.AppSettings appSettingsProvider
) : DbContext(dbContextOptions)
{
    public DbSet<Authentication> Authentications { get; set; }
    public DbSet<User> Users { get; set; }
    public DbSet<Subject> Subjects { get; set; }
    public DbSet<AssignedSubject> AssignedSubjects { get; set; }
    public DbSet<Lesson> Lessons { get; set; }
    public DbSet<Grade> Grades { get; set; }
    public DbSet<RetakeSchedule> RetakeSchedules { get; set; }
    public DbSet<Retake> Retakes { get; set; }
    public DbSet<SupportChatMessage> SupportChatMessages { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        string tablePrefix = appSettingsProvider.Database.TablePrefix;

        foreach (IMutableEntityType entityType in modelBuilder.Model.GetEntityTypes())
        {
            string? tableName = entityType.GetTableName();

            if (string.IsNullOrEmpty(tableName))
                continue;

            entityType.SetTableName($"{tablePrefix}{tableName}");
        }

        modelBuilder.Entity<User>()
            .Property(x => x.Login)
            .HasConversion(
                x => x.ToLowerInvariant(),
                x => x
            );

        modelBuilder.Entity<Authentication>()
            .HasOne(x => x.User)
            .WithMany(x => x.AuthorizationTokens)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<AssignedSubject>()
            .HasKey(x => new { x.UserId, x.SubjectId });

        modelBuilder.Entity<AssignedSubject>()
            .HasOne(x => x.User)
            .WithMany(x => x.AssignedSubjects)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<AssignedSubject>()
            .HasOne(x => x.Subject)
            .WithMany(x => x.AssignedSubjects)
            .HasForeignKey(x => x.SubjectId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Lesson>()
            .HasOne(x => x.Subject)
            .WithMany(x => x.Lessons)
            .HasForeignKey(x => x.SubjectId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Grade>()
            .HasKey(x => new { x.StudentId, x.LessonId });

        modelBuilder.Entity<Grade>()
            .HasOne(x => x.Lesson)
            .WithMany(x => x.Grades)
            .HasForeignKey(x => x.LessonId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Grade>()
            .HasOne(x => x.Student)
            .WithMany(x => x.Grades)
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<RetakeSchedule>()
            .HasOne(x => x.Subject)
            .WithMany(x => x.RetakeSchedules)
            .HasForeignKey(x => x.SubjectId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Retake>()
            .HasOne(x => x.User)
            .WithMany(x => x.Retakes)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Retake>()
            .HasOne(x => x.Schedule)
            .WithMany(x => x.Retakes)
            .HasForeignKey(x => x.ScheduleId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<SupportChatMessage>()
            .HasOne(x => x.User)
            .WithMany(x => x.SupportChatMessages)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<SupportChatMessage>()
            .HasOne(x => x.Sender)
            .WithMany()
            .HasForeignKey(x => x.SenderId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
