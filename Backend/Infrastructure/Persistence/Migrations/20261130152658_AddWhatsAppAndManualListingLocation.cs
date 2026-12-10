using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddWhatsAppAndManualListingLocation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "WhatsAppNumber",
                table: "Users",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WhatsAppNumber",
                table: "PurchaseRequests",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ManualVillageName",
                table: "PropertyRequirements",
                type: "nvarchar(160)",
                maxLength: 160,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ManualZoneName",
                table: "PropertyRequirements",
                type: "nvarchar(160)",
                maxLength: 160,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WhatsAppNumber",
                table: "PropertyRequirements",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "ZoneId",
                table: "PropertyListingRequests",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "VillageId",
                table: "PropertyListingRequests",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<string>(
                name: "ManualVillageName",
                table: "PropertyListingRequests",
                type: "nvarchar(160)",
                maxLength: 160,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ManualZoneName",
                table: "PropertyListingRequests",
                type: "nvarchar(160)",
                maxLength: 160,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Purpose",
                table: "PropertyListingRequests",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WhatsAppNumber",
                table: "PropertyListingRequests",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WhatsAppNumber",
                table: "BookingRequests",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "WhatsAppNumber",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "WhatsAppNumber",
                table: "PurchaseRequests");

            migrationBuilder.DropColumn(
                name: "ManualVillageName",
                table: "PropertyRequirements");

            migrationBuilder.DropColumn(
                name: "ManualZoneName",
                table: "PropertyRequirements");

            migrationBuilder.DropColumn(
                name: "WhatsAppNumber",
                table: "PropertyRequirements");

            migrationBuilder.DropColumn(
                name: "ManualVillageName",
                table: "PropertyListingRequests");

            migrationBuilder.DropColumn(
                name: "ManualZoneName",
                table: "PropertyListingRequests");

            migrationBuilder.DropColumn(
                name: "Purpose",
                table: "PropertyListingRequests");

            migrationBuilder.DropColumn(
                name: "WhatsAppNumber",
                table: "PropertyListingRequests");

            migrationBuilder.DropColumn(
                name: "WhatsAppNumber",
                table: "BookingRequests");

            migrationBuilder.AlterColumn<int>(
                name: "ZoneId",
                table: "PropertyListingRequests",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "VillageId",
                table: "PropertyListingRequests",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);
        }
    }
}
