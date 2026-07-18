using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HSoft.Boardgame.Api.Migrations
{
    /// <inheritdoc />
    public partial class RemoveNickField : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Nick",
                table: "Users");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Nick",
                table: "Users",
                type: "TEXT",
                maxLength: 50,
                nullable: true);
        }
    }
}
