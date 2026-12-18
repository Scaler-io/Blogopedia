using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IdentityServer.Host.Data.Migrations.AdminIdentity
{
    /// <inheritdoc />
    public partial class AddAdminAccountSecurity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "PasswordChangedAt",
                table: "AspNetUsers",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TwoFactorChannel",
                table: "AspNetUsers",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "Email");

            migrationBuilder.Sql(
                """
                UPDATE "AspNetUsers"
                SET "TwoFactorEnabled" = TRUE,
                    "TwoFactorChannel" = 'Email',
                    "PasswordChangedAt" = COALESCE("PasswordChangedAt", "CreatedAt")
                WHERE "TwoFactorEnabled" = FALSE OR "TwoFactorChannel" IS NULL OR "TwoFactorChannel" = '';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PasswordChangedAt",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "TwoFactorChannel",
                table: "AspNetUsers");
        }
    }
}
