using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IdentityServer.Host.Data.Migrations.UserIdentity
{
    /// <inheritdoc />
    public partial class AddUserAccountSecurity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "TwoFactorChannel",
                table: "AspNetUsers",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "Email");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TwoFactorChannel",
                table: "AspNetUsers");
        }
    }
}
