using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hader.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMultiTenancySaaSFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PayrollRuns_Year_Month",
                table: "PayrollRuns");

            migrationBuilder.DropCheckConstraint(
                name: "CK_PayrollRules_SingleRow",
                table: "PayrollRules");

            migrationBuilder.DropIndex(
                name: "IX_Holidays_Date",
                table: "Holidays");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CompanySettings_SingleRow",
                table: "CompanySettings");

            migrationBuilder.AlterColumn<string>(
                name: "Role",
                table: "Users",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20);

            migrationBuilder.AddColumn<string>(
                name: "AdminTier",
                table: "Users",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CompanyId",
                table: "Users",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CompanyId",
                table: "SalaryProfiles",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "DeviceId",
                table: "RefreshTokens",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AddColumn<Guid>(
                name: "CompanyId",
                table: "RefreshTokens",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "WebSessionId",
                table: "RefreshTokens",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CompanyId",
                table: "RecoveryCodes",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CompanyId",
                table: "PushTokens",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CompanyId",
                table: "PayrollRuns",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CompanyId",
                table: "PayrollRules",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CompanyId",
                table: "PayrollItems",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CompanyId",
                table: "Notifications",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CompanyId",
                table: "LeaveRequests",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CompanyId",
                table: "LeaveBalances",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CompanyId",
                table: "Holidays",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CompanyId",
                table: "Devices",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CompanyId",
                table: "CorrectionRequests",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CompanyId",
                table: "CompanySettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CompanyId",
                table: "AuthChallenges",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CompanyId",
                table: "AuditLogs",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CompanyId",
                table: "Attendance",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CompanyId",
                table: "Announcements",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CompanyId",
                table: "AnnouncementReads",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Companies",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Slug = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    LegalName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Phone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Address = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Industry = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    SubscriptionPlanCode = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    SuspensionReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ActivatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SuspendedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedByPlatformAdminId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Version = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Companies", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WebSessions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UserAgent = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    IpAddress = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RevokedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WebSessions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WebSessions_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WebSessions_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.Sql(@"
EXEC(N'
IF EXISTS (SELECT 1 FROM [CompanySettings]) OR EXISTS (SELECT 1 FROM [Users])
BEGIN
    DECLARE @InitialCompanyId uniqueidentifier = (SELECT TOP 1 [Id] FROM [Companies]);
    IF @InitialCompanyId IS NULL
    BEGIN
        SET @InitialCompanyId = ''11111111-1111-1111-1111-111111111111'';
        DECLARE @ExistingCompanyName nvarchar(150) = ISNULL((SELECT TOP 1 [CompanyName] FROM [CompanySettings] ORDER BY [Id]), N''Hader'');
        INSERT INTO [Companies] ([Id], [Name], [Slug], [Email], [Status], [ActivatedAtUtc], [CreatedAtUtc], [Version])
        VALUES (@InitialCompanyId, @ExistingCompanyName, N''hader-default'', N''contact@hader.local'', N''Active'', SYSUTCDATETIME(), SYSUTCDATETIME(), 1);
    END;

    UPDATE [Users]
    SET [CompanyId] = @InitialCompanyId
    WHERE [CompanyId] IS NULL AND [Role] <> N''PlatformSuperAdmin'';

    UPDATE [Users]
    SET [AdminTier] = N''Primary''
    WHERE [Role] = N''Admin'' AND [AdminTier] IS NULL;

    UPDATE [CompanySettings] SET [CompanyId] = @InitialCompanyId WHERE [CompanyId] IS NULL;
    UPDATE [PayrollRules] SET [CompanyId] = @InitialCompanyId WHERE [CompanyId] IS NULL;
    UPDATE [Holidays] SET [CompanyId] = @InitialCompanyId WHERE [CompanyId] IS NULL;
    UPDATE [Devices] SET [CompanyId] = @InitialCompanyId WHERE [CompanyId] IS NULL;
    UPDATE [AuthChallenges] SET [CompanyId] = @InitialCompanyId WHERE [CompanyId] IS NULL;
    UPDATE [RefreshTokens] SET [CompanyId] = @InitialCompanyId WHERE [CompanyId] IS NULL;
    UPDATE [RecoveryCodes] SET [CompanyId] = @InitialCompanyId WHERE [CompanyId] IS NULL;
    UPDATE [Attendance] SET [CompanyId] = @InitialCompanyId WHERE [CompanyId] IS NULL;
    UPDATE [AuditLogs] SET [CompanyId] = @InitialCompanyId WHERE [CompanyId] IS NULL;
    UPDATE [LeaveRequests] SET [CompanyId] = @InitialCompanyId WHERE [CompanyId] IS NULL;
    UPDATE [LeaveBalances] SET [CompanyId] = @InitialCompanyId WHERE [CompanyId] IS NULL;
    UPDATE [CorrectionRequests] SET [CompanyId] = @InitialCompanyId WHERE [CompanyId] IS NULL;
    UPDATE [Notifications] SET [CompanyId] = @InitialCompanyId WHERE [CompanyId] IS NULL;
    UPDATE [PushTokens] SET [CompanyId] = @InitialCompanyId WHERE [CompanyId] IS NULL;
    UPDATE [Announcements] SET [CompanyId] = @InitialCompanyId WHERE [CompanyId] IS NULL;
    UPDATE [AnnouncementReads] SET [CompanyId] = @InitialCompanyId WHERE [CompanyId] IS NULL;
    UPDATE [SalaryProfiles] SET [CompanyId] = @InitialCompanyId WHERE [CompanyId] IS NULL;
    UPDATE [PayrollRuns] SET [CompanyId] = @InitialCompanyId WHERE [CompanyId] IS NULL;
    UPDATE [PayrollItems] SET [CompanyId] = @InitialCompanyId WHERE [CompanyId] IS NULL;
END;
');
");

            migrationBuilder.AlterColumn<Guid>(name: "CompanyId", table: "SalaryProfiles", type: "uniqueidentifier", nullable: false, oldClrType: typeof(Guid), oldType: "uniqueidentifier", oldNullable: true);
            migrationBuilder.AlterColumn<Guid>(name: "CompanyId", table: "RecoveryCodes", type: "uniqueidentifier", nullable: false, oldClrType: typeof(Guid), oldType: "uniqueidentifier", oldNullable: true);
            migrationBuilder.AlterColumn<Guid>(name: "CompanyId", table: "PushTokens", type: "uniqueidentifier", nullable: false, oldClrType: typeof(Guid), oldType: "uniqueidentifier", oldNullable: true);
            migrationBuilder.AlterColumn<Guid>(name: "CompanyId", table: "PayrollRuns", type: "uniqueidentifier", nullable: false, oldClrType: typeof(Guid), oldType: "uniqueidentifier", oldNullable: true);
            migrationBuilder.AlterColumn<Guid>(name: "CompanyId", table: "PayrollRules", type: "uniqueidentifier", nullable: false, oldClrType: typeof(Guid), oldType: "uniqueidentifier", oldNullable: true);
            migrationBuilder.AlterColumn<Guid>(name: "CompanyId", table: "PayrollItems", type: "uniqueidentifier", nullable: false, oldClrType: typeof(Guid), oldType: "uniqueidentifier", oldNullable: true);
            migrationBuilder.AlterColumn<Guid>(name: "CompanyId", table: "LeaveRequests", type: "uniqueidentifier", nullable: false, oldClrType: typeof(Guid), oldType: "uniqueidentifier", oldNullable: true);
            migrationBuilder.AlterColumn<Guid>(name: "CompanyId", table: "LeaveBalances", type: "uniqueidentifier", nullable: false, oldClrType: typeof(Guid), oldType: "uniqueidentifier", oldNullable: true);
            migrationBuilder.AlterColumn<Guid>(name: "CompanyId", table: "Holidays", type: "uniqueidentifier", nullable: false, oldClrType: typeof(Guid), oldType: "uniqueidentifier", oldNullable: true);
            migrationBuilder.AlterColumn<Guid>(name: "CompanyId", table: "Devices", type: "uniqueidentifier", nullable: false, oldClrType: typeof(Guid), oldType: "uniqueidentifier", oldNullable: true);
            migrationBuilder.AlterColumn<Guid>(name: "CompanyId", table: "CorrectionRequests", type: "uniqueidentifier", nullable: false, oldClrType: typeof(Guid), oldType: "uniqueidentifier", oldNullable: true);
            migrationBuilder.AlterColumn<Guid>(name: "CompanyId", table: "CompanySettings", type: "uniqueidentifier", nullable: false, oldClrType: typeof(Guid), oldType: "uniqueidentifier", oldNullable: true);
            migrationBuilder.AlterColumn<Guid>(name: "CompanyId", table: "AuthChallenges", type: "uniqueidentifier", nullable: false, oldClrType: typeof(Guid), oldType: "uniqueidentifier", oldNullable: true);
            migrationBuilder.AlterColumn<Guid>(name: "CompanyId", table: "Attendance", type: "uniqueidentifier", nullable: false, oldClrType: typeof(Guid), oldType: "uniqueidentifier", oldNullable: true);
            migrationBuilder.AlterColumn<Guid>(name: "CompanyId", table: "Announcements", type: "uniqueidentifier", nullable: false, oldClrType: typeof(Guid), oldType: "uniqueidentifier", oldNullable: true);
            migrationBuilder.AlterColumn<Guid>(name: "CompanyId", table: "AnnouncementReads", type: "uniqueidentifier", nullable: false, oldClrType: typeof(Guid), oldType: "uniqueidentifier", oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Users_CompanyId_Role_IsActive",
                table: "Users",
                columns: new[] { "CompanyId", "Role", "IsActive" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Users_Role_CompanyId",
                table: "Users",
                sql: "(Role = 'PlatformSuperAdmin' AND CompanyId IS NULL) OR (Role <> 'PlatformSuperAdmin' AND CompanyId IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_SalaryProfiles_CompanyId",
                table: "SalaryProfiles",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokens_CompanyId",
                table: "RefreshTokens",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokens_WebSessionId",
                table: "RefreshTokens",
                column: "WebSessionId");

            migrationBuilder.CreateIndex(
                name: "IX_RecoveryCodes_CompanyId",
                table: "RecoveryCodes",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_PushTokens_CompanyId",
                table: "PushTokens",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_PayrollRuns_CompanyId_Year_Month",
                table: "PayrollRuns",
                columns: new[] { "CompanyId", "Year", "Month" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PayrollRules_CompanyId",
                table: "PayrollRules",
                column: "CompanyId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PayrollItems_CompanyId",
                table: "PayrollItems",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_CompanyId",
                table: "Notifications",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_LeaveRequests_CompanyId_Status_CreatedAtUtc",
                table: "LeaveRequests",
                columns: new[] { "CompanyId", "Status", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_LeaveBalances_CompanyId",
                table: "LeaveBalances",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_Holidays_CompanyId_Date",
                table: "Holidays",
                columns: new[] { "CompanyId", "Date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Devices_CompanyId",
                table: "Devices",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_CorrectionRequests_CompanyId_Status_CreatedAtUtc",
                table: "CorrectionRequests",
                columns: new[] { "CompanyId", "Status", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_CompanySettings_CompanyId",
                table: "CompanySettings",
                column: "CompanyId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AuthChallenges_CompanyId",
                table: "AuthChallenges",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_CompanyId_CreatedAtUtc",
                table: "AuditLogs",
                columns: new[] { "CompanyId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Attendance_CompanyId_WorkDate",
                table: "Attendance",
                columns: new[] { "CompanyId", "WorkDate" });

            migrationBuilder.CreateIndex(
                name: "IX_Announcements_CompanyId_IsPinned_CreatedAtUtc",
                table: "Announcements",
                columns: new[] { "CompanyId", "IsPinned", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_AnnouncementReads_CompanyId",
                table: "AnnouncementReads",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_Companies_Slug",
                table: "Companies",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Companies_Status",
                table: "Companies",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_WebSessions_CompanyId",
                table: "WebSessions",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_WebSessions_UserId_IsActive",
                table: "WebSessions",
                columns: new[] { "UserId", "IsActive" });

            migrationBuilder.AddForeignKey(
                name: "FK_AnnouncementReads_Companies_CompanyId",
                table: "AnnouncementReads",
                column: "CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Announcements_Companies_CompanyId",
                table: "Announcements",
                column: "CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Attendance_Companies_CompanyId",
                table: "Attendance",
                column: "CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AuditLogs_Companies_CompanyId",
                table: "AuditLogs",
                column: "CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AuthChallenges_Companies_CompanyId",
                table: "AuthChallenges",
                column: "CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CompanySettings_Companies_CompanyId",
                table: "CompanySettings",
                column: "CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CorrectionRequests_Companies_CompanyId",
                table: "CorrectionRequests",
                column: "CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Devices_Companies_CompanyId",
                table: "Devices",
                column: "CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Holidays_Companies_CompanyId",
                table: "Holidays",
                column: "CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_LeaveBalances_Companies_CompanyId",
                table: "LeaveBalances",
                column: "CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_LeaveRequests_Companies_CompanyId",
                table: "LeaveRequests",
                column: "CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Notifications_Companies_CompanyId",
                table: "Notifications",
                column: "CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PayrollItems_Companies_CompanyId",
                table: "PayrollItems",
                column: "CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PayrollRules_Companies_CompanyId",
                table: "PayrollRules",
                column: "CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PayrollRuns_Companies_CompanyId",
                table: "PayrollRuns",
                column: "CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PushTokens_Companies_CompanyId",
                table: "PushTokens",
                column: "CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RecoveryCodes_Companies_CompanyId",
                table: "RecoveryCodes",
                column: "CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RefreshTokens_Companies_CompanyId",
                table: "RefreshTokens",
                column: "CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RefreshTokens_WebSessions_WebSessionId",
                table: "RefreshTokens",
                column: "WebSessionId",
                principalTable: "WebSessions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SalaryProfiles_Companies_CompanyId",
                table: "SalaryProfiles",
                column: "CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Users_Companies_CompanyId",
                table: "Users",
                column: "CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AnnouncementReads_Companies_CompanyId",
                table: "AnnouncementReads");

            migrationBuilder.DropForeignKey(
                name: "FK_Announcements_Companies_CompanyId",
                table: "Announcements");

            migrationBuilder.DropForeignKey(
                name: "FK_Attendance_Companies_CompanyId",
                table: "Attendance");

            migrationBuilder.DropForeignKey(
                name: "FK_AuditLogs_Companies_CompanyId",
                table: "AuditLogs");

            migrationBuilder.DropForeignKey(
                name: "FK_AuthChallenges_Companies_CompanyId",
                table: "AuthChallenges");

            migrationBuilder.DropForeignKey(
                name: "FK_CompanySettings_Companies_CompanyId",
                table: "CompanySettings");

            migrationBuilder.DropForeignKey(
                name: "FK_CorrectionRequests_Companies_CompanyId",
                table: "CorrectionRequests");

            migrationBuilder.DropForeignKey(
                name: "FK_Devices_Companies_CompanyId",
                table: "Devices");

            migrationBuilder.DropForeignKey(
                name: "FK_Holidays_Companies_CompanyId",
                table: "Holidays");

            migrationBuilder.DropForeignKey(
                name: "FK_LeaveBalances_Companies_CompanyId",
                table: "LeaveBalances");

            migrationBuilder.DropForeignKey(
                name: "FK_LeaveRequests_Companies_CompanyId",
                table: "LeaveRequests");

            migrationBuilder.DropForeignKey(
                name: "FK_Notifications_Companies_CompanyId",
                table: "Notifications");

            migrationBuilder.DropForeignKey(
                name: "FK_PayrollItems_Companies_CompanyId",
                table: "PayrollItems");

            migrationBuilder.DropForeignKey(
                name: "FK_PayrollRules_Companies_CompanyId",
                table: "PayrollRules");

            migrationBuilder.DropForeignKey(
                name: "FK_PayrollRuns_Companies_CompanyId",
                table: "PayrollRuns");

            migrationBuilder.DropForeignKey(
                name: "FK_PushTokens_Companies_CompanyId",
                table: "PushTokens");

            migrationBuilder.DropForeignKey(
                name: "FK_RecoveryCodes_Companies_CompanyId",
                table: "RecoveryCodes");

            migrationBuilder.DropForeignKey(
                name: "FK_RefreshTokens_Companies_CompanyId",
                table: "RefreshTokens");

            migrationBuilder.DropForeignKey(
                name: "FK_RefreshTokens_WebSessions_WebSessionId",
                table: "RefreshTokens");

            migrationBuilder.DropForeignKey(
                name: "FK_SalaryProfiles_Companies_CompanyId",
                table: "SalaryProfiles");

            migrationBuilder.DropForeignKey(
                name: "FK_Users_Companies_CompanyId",
                table: "Users");

            migrationBuilder.DropTable(
                name: "WebSessions");

            migrationBuilder.DropTable(
                name: "Companies");

            migrationBuilder.DropIndex(
                name: "IX_Users_CompanyId_Role_IsActive",
                table: "Users");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Users_Role_CompanyId",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_SalaryProfiles_CompanyId",
                table: "SalaryProfiles");

            migrationBuilder.DropIndex(
                name: "IX_RefreshTokens_CompanyId",
                table: "RefreshTokens");

            migrationBuilder.DropIndex(
                name: "IX_RefreshTokens_WebSessionId",
                table: "RefreshTokens");

            migrationBuilder.DropIndex(
                name: "IX_RecoveryCodes_CompanyId",
                table: "RecoveryCodes");

            migrationBuilder.DropIndex(
                name: "IX_PushTokens_CompanyId",
                table: "PushTokens");

            migrationBuilder.DropIndex(
                name: "IX_PayrollRuns_CompanyId_Year_Month",
                table: "PayrollRuns");

            migrationBuilder.DropIndex(
                name: "IX_PayrollRules_CompanyId",
                table: "PayrollRules");

            migrationBuilder.DropIndex(
                name: "IX_PayrollItems_CompanyId",
                table: "PayrollItems");

            migrationBuilder.DropIndex(
                name: "IX_Notifications_CompanyId",
                table: "Notifications");

            migrationBuilder.DropIndex(
                name: "IX_LeaveRequests_CompanyId_Status_CreatedAtUtc",
                table: "LeaveRequests");

            migrationBuilder.DropIndex(
                name: "IX_LeaveBalances_CompanyId",
                table: "LeaveBalances");

            migrationBuilder.DropIndex(
                name: "IX_Holidays_CompanyId_Date",
                table: "Holidays");

            migrationBuilder.DropIndex(
                name: "IX_Devices_CompanyId",
                table: "Devices");

            migrationBuilder.DropIndex(
                name: "IX_CorrectionRequests_CompanyId_Status_CreatedAtUtc",
                table: "CorrectionRequests");

            migrationBuilder.DropIndex(
                name: "IX_CompanySettings_CompanyId",
                table: "CompanySettings");

            migrationBuilder.DropIndex(
                name: "IX_AuthChallenges_CompanyId",
                table: "AuthChallenges");

            migrationBuilder.DropIndex(
                name: "IX_AuditLogs_CompanyId_CreatedAtUtc",
                table: "AuditLogs");

            migrationBuilder.DropIndex(
                name: "IX_Attendance_CompanyId_WorkDate",
                table: "Attendance");

            migrationBuilder.DropIndex(
                name: "IX_Announcements_CompanyId_IsPinned_CreatedAtUtc",
                table: "Announcements");

            migrationBuilder.DropIndex(
                name: "IX_AnnouncementReads_CompanyId",
                table: "AnnouncementReads");

            migrationBuilder.DropColumn(
                name: "AdminTier",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "SalaryProfiles");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "RefreshTokens");

            migrationBuilder.DropColumn(
                name: "WebSessionId",
                table: "RefreshTokens");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "RecoveryCodes");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "PushTokens");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "PayrollRuns");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "PayrollRules");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "PayrollItems");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "Notifications");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "LeaveRequests");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "LeaveBalances");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "Holidays");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "Devices");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "CorrectionRequests");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "CompanySettings");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "AuthChallenges");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "AuditLogs");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "Attendance");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "Announcements");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "AnnouncementReads");

            migrationBuilder.AlterColumn<string>(
                name: "Role",
                table: "Users",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(32)",
                oldMaxLength: 32);

            migrationBuilder.AlterColumn<Guid>(
                name: "DeviceId",
                table: "RefreshTokens",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_PayrollRuns_Year_Month",
                table: "PayrollRuns",
                columns: new[] { "Year", "Month" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_PayrollRules_SingleRow",
                table: "PayrollRules",
                sql: "[Id] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_Holidays_Date",
                table: "Holidays",
                column: "Date",
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_CompanySettings_SingleRow",
                table: "CompanySettings",
                sql: "Id = 1");
        }
    }
}
