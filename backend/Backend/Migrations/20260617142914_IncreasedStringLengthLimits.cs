using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Migrations
{
    /// <inheritdoc />
    public partial class IncreasedStringLengthLimits : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Summary",
                table: "Transcripts",
                type: "character varying(100000)",
                maxLength: 100000,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(50000)",
                oldMaxLength: 50000);

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                table: "Transcripts",
                type: "character varying(10000)",
                maxLength: 10000,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(1000)",
                oldMaxLength: 1000);

            migrationBuilder.AlterColumn<string>(
                name: "ContentRaw",
                table: "Transcripts",
                type: "character varying(5000000)",
                maxLength: 5000000,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(2000000)",
                oldMaxLength: 2000000);

            migrationBuilder.AlterColumn<string>(
                name: "Content",
                table: "Transcripts",
                type: "character varying(5000000)",
                maxLength: 5000000,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(2000000)",
                oldMaxLength: 2000000);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Summary",
                table: "Transcripts",
                type: "character varying(50000)",
                maxLength: 50000,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100000)",
                oldMaxLength: 100000);

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                table: "Transcripts",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(10000)",
                oldMaxLength: 10000);

            migrationBuilder.AlterColumn<string>(
                name: "ContentRaw",
                table: "Transcripts",
                type: "character varying(2000000)",
                maxLength: 2000000,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(5000000)",
                oldMaxLength: 5000000);

            migrationBuilder.AlterColumn<string>(
                name: "Content",
                table: "Transcripts",
                type: "character varying(2000000)",
                maxLength: 2000000,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(5000000)",
                oldMaxLength: 5000000);
        }
    }
}
