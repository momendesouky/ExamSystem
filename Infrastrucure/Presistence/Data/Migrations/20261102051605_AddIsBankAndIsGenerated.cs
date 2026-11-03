using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Presistence.Data.Migrations
{
    
    public partial class AddIsBankAndIsGenerated : Migration
    {
        
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsBank",
                table: "Questions",
                type: "bit",
                nullable: false,
                
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsGenerated",
                table: "Exams",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsBank",
                table: "Questions");

            migrationBuilder.DropColumn(
                name: "IsGenerated",
                table: "Exams");
        }
    }
}
