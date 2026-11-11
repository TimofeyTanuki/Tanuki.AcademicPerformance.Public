using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tanuki.AcademicPerformance.WebAPI.Migrations
{
    /// <inheritdoc />
    public partial class init : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "ap_subjects",
                columns: table => new
                {
                    id = table.Column<uint>(type: "int unsigned", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    name = table.Column<string>(type: "varchar(128)", maxLength: 128, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ap_subjects", x => x.id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "ap_users",
                columns: table => new
                {
                    id = table.Column<uint>(type: "int unsigned", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    login = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    first_name = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    last_name = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    role = table.Column<byte>(type: "tinyint unsigned", nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ap_users", x => x.id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "ap_lessons",
                columns: table => new
                {
                    id = table.Column<ulong>(type: "bigint unsigned", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    subject_id = table.Column<uint>(type: "int unsigned", nullable: false),
                    is_debtful = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ap_lessons", x => x.id);
                    table.ForeignKey(
                        name: "FK_ap_lessons_ap_subjects_subject_id",
                        column: x => x.subject_id,
                        principalTable: "ap_subjects",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "ap_retake_schedules",
                columns: table => new
                {
                    id = table.Column<uint>(type: "int unsigned", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    subject_id = table.Column<uint>(type: "int unsigned", nullable: false),
                    time = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    capacity = table.Column<ushort>(type: "smallint unsigned", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ap_retake_schedules", x => x.id);
                    table.ForeignKey(
                        name: "FK_ap_retake_schedules_ap_subjects_subject_id",
                        column: x => x.subject_id,
                        principalTable: "ap_subjects",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "ap_assigned_subjects",
                columns: table => new
                {
                    user_id = table.Column<uint>(type: "int unsigned", nullable: false),
                    subject_id = table.Column<uint>(type: "int unsigned", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ap_assigned_subjects", x => new { x.user_id, x.subject_id });
                    table.ForeignKey(
                        name: "FK_ap_assigned_subjects_ap_subjects_subject_id",
                        column: x => x.subject_id,
                        principalTable: "ap_subjects",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ap_assigned_subjects_ap_users_user_id",
                        column: x => x.user_id,
                        principalTable: "ap_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "ap_authentications",
                columns: table => new
                {
                    id = table.Column<ulong>(type: "bigint unsigned", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    user_id = table.Column<uint>(type: "int unsigned", nullable: false),
                    refresh_token_hash = table.Column<byte[]>(type: "BINARY(32)", maxLength: 32, nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    expires_at = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    used_at = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ap_authentications", x => x.id);
                    table.ForeignKey(
                        name: "FK_ap_authentications_ap_users_user_id",
                        column: x => x.user_id,
                        principalTable: "ap_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "ap_grades",
                columns: table => new
                {
                    lesson_id = table.Column<ulong>(type: "bigint unsigned", nullable: false),
                    student_id = table.Column<uint>(type: "int unsigned", nullable: false),
                    value = table.Column<byte>(type: "tinyint unsigned", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ap_grades", x => new { x.student_id, x.lesson_id });
                    table.ForeignKey(
                        name: "FK_ap_grades_ap_lessons_lesson_id",
                        column: x => x.lesson_id,
                        principalTable: "ap_lessons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ap_grades_ap_users_student_id",
                        column: x => x.student_id,
                        principalTable: "ap_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "ap_retakes",
                columns: table => new
                {
                    id = table.Column<uint>(type: "int unsigned", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    user_id = table.Column<uint>(type: "int unsigned", nullable: false),
                    schedule_id = table.Column<uint>(type: "int unsigned", nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    status = table.Column<byte>(type: "tinyint unsigned", nullable: false),
                    student_comment = table.Column<string>(type: "varchar(256)", maxLength: 256, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    teacher_comment = table.Column<string>(type: "varchar(256)", maxLength: 256, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ap_retakes", x => x.id);
                    table.ForeignKey(
                        name: "FK_ap_retakes_ap_retake_schedules_schedule_id",
                        column: x => x.schedule_id,
                        principalTable: "ap_retake_schedules",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ap_retakes_ap_users_user_id",
                        column: x => x.user_id,
                        principalTable: "ap_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_ap_assigned_subjects_subject_id",
                table: "ap_assigned_subjects",
                column: "subject_id");

            migrationBuilder.CreateIndex(
                name: "IX_ap_assigned_subjects_user_id_subject_id",
                table: "ap_assigned_subjects",
                columns: new[] { "user_id", "subject_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ap_authentications_refresh_token_hash",
                table: "ap_authentications",
                column: "refresh_token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ap_authentications_used_at",
                table: "ap_authentications",
                column: "used_at");

            migrationBuilder.CreateIndex(
                name: "IX_ap_authentications_user_id",
                table: "ap_authentications",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_ap_grades_lesson_id",
                table: "ap_grades",
                column: "lesson_id");

            migrationBuilder.CreateIndex(
                name: "IX_ap_grades_student_id_lesson_id",
                table: "ap_grades",
                columns: new[] { "student_id", "lesson_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ap_lessons_subject_id",
                table: "ap_lessons",
                column: "subject_id");

            migrationBuilder.CreateIndex(
                name: "IX_ap_retake_schedules_subject_id",
                table: "ap_retake_schedules",
                column: "subject_id");

            migrationBuilder.CreateIndex(
                name: "IX_ap_retakes_schedule_id",
                table: "ap_retakes",
                column: "schedule_id");

            migrationBuilder.CreateIndex(
                name: "IX_ap_retakes_user_id",
                table: "ap_retakes",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_ap_users_login",
                table: "ap_users",
                column: "login",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ap_assigned_subjects");

            migrationBuilder.DropTable(
                name: "ap_authentications");

            migrationBuilder.DropTable(
                name: "ap_grades");

            migrationBuilder.DropTable(
                name: "ap_retakes");

            migrationBuilder.DropTable(
                name: "ap_lessons");

            migrationBuilder.DropTable(
                name: "ap_retake_schedules");

            migrationBuilder.DropTable(
                name: "ap_users");

            migrationBuilder.DropTable(
                name: "ap_subjects");
        }
    }
}
