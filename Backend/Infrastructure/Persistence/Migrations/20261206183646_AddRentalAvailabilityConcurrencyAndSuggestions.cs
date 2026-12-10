using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRentalAvailabilityConcurrencyAndSuggestions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "RentalAvailabilityVersion",
                table: "Properties",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "SuggestedEndDate",
                table: "BookingRequests",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SuggestedPropertyId",
                table: "BookingRequests",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "SuggestedStartDate",
                table: "BookingRequests",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SuggestionStatus",
                table: "BookingRequests",
                type: "nvarchar(16)",
                maxLength: 16,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_BookingRequests_SuggestedPropertyId",
                table: "BookingRequests",
                column: "SuggestedPropertyId");

            migrationBuilder.AddForeignKey(
                name: "FK_BookingRequests_Properties_SuggestedPropertyId",
                table: "BookingRequests",
                column: "SuggestedPropertyId",
                principalTable: "Properties",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_BookingRequests_Properties_SuggestedPropertyId",
                table: "BookingRequests");

            migrationBuilder.DropIndex(
                name: "IX_BookingRequests_SuggestedPropertyId",
                table: "BookingRequests");

            migrationBuilder.DropColumn(
                name: "RentalAvailabilityVersion",
                table: "Properties");

            migrationBuilder.DropColumn(
                name: "SuggestedEndDate",
                table: "BookingRequests");

            migrationBuilder.DropColumn(
                name: "SuggestedPropertyId",
                table: "BookingRequests");

            migrationBuilder.DropColumn(
                name: "SuggestedStartDate",
                table: "BookingRequests");

            migrationBuilder.DropColumn(
                name: "SuggestionStatus",
                table: "BookingRequests");
        }
    }
}
