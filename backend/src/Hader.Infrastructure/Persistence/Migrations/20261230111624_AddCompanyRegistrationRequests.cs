using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hader.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCompanyRegistrationRequests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CompanyRegistrationRequests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CompanyName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    LegalName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CompanyEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    CompanyPhone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Address = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Industry = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    PrimaryAdminName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    PrimaryAdminEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    PrimaryAdminPhone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    SecondaryAdminName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    SecondaryAdminEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    SecondaryAdminPhone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ReviewedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ReviewedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RejectionReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ApprovedCompanyId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompanyRegistrationRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CompanyRegistrationRequests_Companies_ApprovedCompanyId",
                        column: x => x.ApprovedCompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_CompanyRegistrationRequests_Users_ReviewedById",
                        column: x => x.ReviewedById,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CompanyRegistrationRequests_ApprovedCompanyId",
                table: "CompanyRegistrationRequests",
                column: "ApprovedCompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_CompanyRegistrationRequests_CompanyEmail",
                table: "CompanyRegistrationRequests",
                column: "CompanyEmail");

            migrationBuilder.CreateIndex(
                name: "IX_CompanyRegistrationRequests_ReviewedById",
                table: "CompanyRegistrationRequests",
                column: "ReviewedById");

            migrationBuilder.CreateIndex(
                name: "IX_CompanyRegistrationRequests_Status_CreatedAtUtc",
                table: "CompanyRegistrationRequests",
                columns: new[] { "Status", "CreatedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CompanyRegistrationRequests");
        }
    }
}
