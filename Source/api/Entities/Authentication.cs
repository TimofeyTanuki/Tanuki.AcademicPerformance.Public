using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using IndexAttribute = Microsoft.EntityFrameworkCore.IndexAttribute;

namespace Tanuki.AcademicPerformance.WebAPI.Entities;

[Table("authentications"), PrimaryKey(nameof(Id)), Index(nameof(RefreshTokenHash), IsUnique = true), Index(nameof(UsedAt))]
public sealed class Authentication
{
    [Column("id"), Required]
    public ulong Id { get; set; }

    [Column("user_id"), ForeignKey(nameof(User)), Required]
    public uint UserId { get; set; }

    [Column("refresh_token_hash", TypeName = "BINARY(32)"), Required, StringLength(32)]
    public byte[] RefreshTokenHash { get; set; } = null!;

    [Column("created_at"), Required]
    public DateTime CreatedAt { get; set; }

    [Column("expires_at")]
    public DateTime? ExpiresAt { get; set; }

    [Column("used_at")]
    public DateTime? UsedAt { get; set; }

    public User User { get; set; } = null!;
}
