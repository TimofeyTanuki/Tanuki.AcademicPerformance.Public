using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tanuki.AcademicPerformance.WebAPI.Migrations
{
    /// <inheritdoc />
    public partial class support_chat : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ap_support_chat_messages",
                columns: table => new
                {
                    id = table.Column<ulong>(type: "bigint unsigned", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    user_id = table.Column<uint>(type: "int unsigned", nullable: false),
                    sender_id = table.Column<uint>(type: "int unsigned", nullable: true),
                    text = table.Column<string>(type: "varchar(4096)", maxLength: 4096, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    created_at = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ap_support_chat_messages", x => x.id);
                    table.ForeignKey(
                        name: "FK_ap_support_chat_messages_ap_users_sender_id",
                        column: x => x.sender_id,
                        principalTable: "ap_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_ap_support_chat_messages_ap_users_user_id",
                        column: x => x.user_id,
                        principalTable: "ap_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_ap_support_chat_messages_sender_id",
                table: "ap_support_chat_messages",
                column: "sender_id");

            migrationBuilder.CreateIndex(
                name: "IX_ap_support_chat_messages_user_id_id",
                table: "ap_support_chat_messages",
                columns: new[] { "user_id", "id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ap_support_chat_messages");
        }
    }
}
