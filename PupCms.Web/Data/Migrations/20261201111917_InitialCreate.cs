using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PupCms.Web.Data.Migrations;

/// <inheritdoc />
public partial class _20261201111917_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "AspNetRoles",
            columns: table => new
            {
                Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                NormalizedName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AspNetRoles", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "AspNetUsers",
            columns: table => new
            {
                Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                FullName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                IsApproved = table.Column<bool>(type: "bit", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                UserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                NormalizedUserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                NormalizedEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                EmailConfirmed = table.Column<bool>(type: "bit", nullable: false),
                PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: true),
                SecurityStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                PhoneNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                PhoneNumberConfirmed = table.Column<bool>(type: "bit", nullable: false),
                TwoFactorEnabled = table.Column<bool>(type: "bit", nullable: false),
                LockoutEnd = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                LockoutEnabled = table.Column<bool>(type: "bit", nullable: false),
                AccessFailedCount = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AspNetUsers", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Medicines",
            columns: table => new
            {
                MedicineId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                Unit = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                StockQuantity = table.Column<int>(type: "int", nullable: false),
                ReorderLevel = table.Column<int>(type: "int", nullable: false),
                ExpiryDate = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Medicines", x => x.MedicineId);
            });

        migrationBuilder.CreateTable(
            name: "AspNetRoleClaims",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                RoleId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AspNetRoleClaims", x => x.Id);
                table.ForeignKey(
                    name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
                    column: x => x.RoleId,
                    principalTable: "AspNetRoles",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AspNetUserClaims",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AspNetUserClaims", x => x.Id);
                table.ForeignKey(
                    name: "FK_AspNetUserClaims_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AspNetUserLogins",
            columns: table => new
            {
                LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                ProviderKey = table.Column<string>(type: "nvarchar(450)", nullable: false),
                ProviderDisplayName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                UserId = table.Column<string>(type: "nvarchar(450)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey });
                table.ForeignKey(
                    name: "FK_AspNetUserLogins_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AspNetUserRoles",
            columns: table => new
            {
                UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                RoleId = table.Column<string>(type: "nvarchar(450)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AspNetUserRoles", x => new { x.UserId, x.RoleId });
                table.ForeignKey(
                    name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                    column: x => x.RoleId,
                    principalTable: "AspNetRoles",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_AspNetUserRoles_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AspNetUserTokens",
            columns: table => new
            {
                UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                Name = table.Column<string>(type: "nvarchar(450)", nullable: false),
                Value = table.Column<string>(type: "nvarchar(max)", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AspNetUserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                table.ForeignKey(
                    name: "FK_AspNetUserTokens_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AuditLogs",
            columns: table => new
            {
                AuditLogId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                Action = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                EntityName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                EntityId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Timestamp = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AuditLogs", x => x.AuditLogId);
                table.ForeignKey(
                    name: "FK_AuditLogs_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Patients",
            columns: table => new
            {
                PatientId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                UserId = table.Column<string>(type: "nvarchar(450)", nullable: true),
                IdNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                FirstName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                LastName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                MiddleName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                Sex = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                DateOfBirth = table.Column<DateTime>(type: "datetime2", nullable: false),
                College = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                Program = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                YearLevel = table.Column<int>(type: "int", nullable: false),
                ContactNo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                EmergencyContactName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                EmergencyContactNo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Patients", x => x.PatientId);
                table.ForeignKey(
                    name: "FK_Patients_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Visits",
            columns: table => new
            {
                VisitId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                PatientId = table.Column<int>(type: "int", nullable: false),
                ClinicianId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                VisitDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                Complaint = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                Temperature = table.Column<decimal>(type: "decimal(4,1)", precision: 4, scale: 1, nullable: false),
                BloodPressure = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                PulseRate = table.Column<int>(type: "int", nullable: false),
                Assessment = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                ActionTaken = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Visits", x => x.VisitId);
                table.ForeignKey(
                    name: "FK_Visits_AspNetUsers_ClinicianId",
                    column: x => x.ClinicianId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Visits_Patients_PatientId",
                    column: x => x.PatientId,
                    principalTable: "Patients",
                    principalColumn: "PatientId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "FollowUps",
            columns: table => new
            {
                FollowUpId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                VisitId = table.Column<int>(type: "int", nullable: false),
                PatientId = table.Column<int>(type: "int", nullable: false),
                AssignedClinicianId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                ScheduledDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                Instructions = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                Status = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                Outcome = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                OutcomeNotes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                PreviousFollowUpId = table.Column<int>(type: "int", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_FollowUps", x => x.FollowUpId);
                table.ForeignKey(
                    name: "FK_FollowUps_AspNetUsers_AssignedClinicianId",
                    column: x => x.AssignedClinicianId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_FollowUps_FollowUps_PreviousFollowUpId",
                    column: x => x.PreviousFollowUpId,
                    principalTable: "FollowUps",
                    principalColumn: "FollowUpId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_FollowUps_Patients_PatientId",
                    column: x => x.PatientId,
                    principalTable: "Patients",
                    principalColumn: "PatientId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_FollowUps_Visits_VisitId",
                    column: x => x.VisitId,
                    principalTable: "Visits",
                    principalColumn: "VisitId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "MedicalCertificates",
            columns: table => new
            {
                CertificateId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                ReferenceNo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                VisitId = table.Column<int>(type: "int", nullable: false),
                PatientId = table.Column<int>(type: "int", nullable: false),
                IssuedById = table.Column<string>(type: "nvarchar(450)", nullable: false),
                IssuedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                ExcusedFrom = table.Column<DateTime>(type: "datetime2", nullable: false),
                ExcusedTo = table.Column<DateTime>(type: "datetime2", nullable: false),
                Remarks = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MedicalCertificates", x => x.CertificateId);
                table.ForeignKey(
                    name: "FK_MedicalCertificates_AspNetUsers_IssuedById",
                    column: x => x.IssuedById,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_MedicalCertificates_Patients_PatientId",
                    column: x => x.PatientId,
                    principalTable: "Patients",
                    principalColumn: "PatientId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_MedicalCertificates_Visits_VisitId",
                    column: x => x.VisitId,
                    principalTable: "Visits",
                    principalColumn: "VisitId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "MedicineDispensed",
            columns: table => new
            {
                DispensedId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                VisitId = table.Column<int>(type: "int", nullable: false),
                MedicineId = table.Column<int>(type: "int", nullable: false),
                Quantity = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MedicineDispensed", x => x.DispensedId);
                table.ForeignKey(
                    name: "FK_MedicineDispensed_Medicines_MedicineId",
                    column: x => x.MedicineId,
                    principalTable: "Medicines",
                    principalColumn: "MedicineId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_MedicineDispensed_Visits_VisitId",
                    column: x => x.VisitId,
                    principalTable: "Visits",
                    principalColumn: "VisitId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "CertificateShares",
            columns: table => new
            {
                ShareId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                CertificateId = table.Column<int>(type: "int", nullable: false),
                ProfessorId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                SharedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                RevokedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                ViewedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CertificateShares", x => x.ShareId);
                table.ForeignKey(
                    name: "FK_CertificateShares_AspNetUsers_ProfessorId",
                    column: x => x.ProfessorId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_CertificateShares_MedicalCertificates_CertificateId",
                    column: x => x.CertificateId,
                    principalTable: "MedicalCertificates",
                    principalColumn: "CertificateId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AspNetRoleClaims_RoleId",
            table: "AspNetRoleClaims",
            column: "RoleId");

        migrationBuilder.CreateIndex(
            name: "RoleNameIndex",
            table: "AspNetRoles",
            column: "NormalizedName",
            unique: true,
            filter: "[NormalizedName] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_AspNetUserClaims_UserId",
            table: "AspNetUserClaims",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_AspNetUserLogins_UserId",
            table: "AspNetUserLogins",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_AspNetUserRoles_RoleId",
            table: "AspNetUserRoles",
            column: "RoleId");

        migrationBuilder.CreateIndex(
            name: "EmailIndex",
            table: "AspNetUsers",
            column: "NormalizedEmail");

        migrationBuilder.CreateIndex(
            name: "UserNameIndex",
            table: "AspNetUsers",
            column: "NormalizedUserName",
            unique: true,
            filter: "[NormalizedUserName] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_AuditLogs_UserId",
            table: "AuditLogs",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_CertificateShares_CertificateId",
            table: "CertificateShares",
            column: "CertificateId");

        migrationBuilder.CreateIndex(
            name: "IX_CertificateShares_ProfessorId",
            table: "CertificateShares",
            column: "ProfessorId");

        migrationBuilder.CreateIndex(
            name: "IX_FollowUps_AssignedClinicianId",
            table: "FollowUps",
            column: "AssignedClinicianId");

        migrationBuilder.CreateIndex(
            name: "IX_FollowUps_PatientId",
            table: "FollowUps",
            column: "PatientId");

        migrationBuilder.CreateIndex(
            name: "IX_FollowUps_PreviousFollowUpId",
            table: "FollowUps",
            column: "PreviousFollowUpId");

        migrationBuilder.CreateIndex(
            name: "IX_FollowUps_VisitId",
            table: "FollowUps",
            column: "VisitId");

        migrationBuilder.CreateIndex(
            name: "IX_MedicalCertificates_IssuedById",
            table: "MedicalCertificates",
            column: "IssuedById");

        migrationBuilder.CreateIndex(
            name: "IX_MedicalCertificates_PatientId",
            table: "MedicalCertificates",
            column: "PatientId");

        migrationBuilder.CreateIndex(
            name: "IX_MedicalCertificates_ReferenceNo",
            table: "MedicalCertificates",
            column: "ReferenceNo",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_MedicalCertificates_VisitId",
            table: "MedicalCertificates",
            column: "VisitId");

        migrationBuilder.CreateIndex(
            name: "IX_MedicineDispensed_MedicineId",
            table: "MedicineDispensed",
            column: "MedicineId");

        migrationBuilder.CreateIndex(
            name: "IX_MedicineDispensed_VisitId",
            table: "MedicineDispensed",
            column: "VisitId");

        migrationBuilder.CreateIndex(
            name: "IX_Patients_IdNumber",
            table: "Patients",
            column: "IdNumber",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Patients_UserId",
            table: "Patients",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_Visits_ClinicianId",
            table: "Visits",
            column: "ClinicianId");

        migrationBuilder.CreateIndex(
            name: "IX_Visits_PatientId",
            table: "Visits",
            column: "PatientId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "AspNetRoleClaims");

        migrationBuilder.DropTable(
            name: "AspNetUserClaims");

        migrationBuilder.DropTable(
            name: "AspNetUserLogins");

        migrationBuilder.DropTable(
            name: "AspNetUserRoles");

        migrationBuilder.DropTable(
            name: "AspNetUserTokens");

        migrationBuilder.DropTable(
            name: "AuditLogs");

        migrationBuilder.DropTable(
            name: "CertificateShares");

        migrationBuilder.DropTable(
            name: "FollowUps");

        migrationBuilder.DropTable(
            name: "MedicineDispensed");

        migrationBuilder.DropTable(
            name: "AspNetRoles");

        migrationBuilder.DropTable(
            name: "MedicalCertificates");

        migrationBuilder.DropTable(
            name: "Medicines");

        migrationBuilder.DropTable(
            name: "Visits");

        migrationBuilder.DropTable(
            name: "Patients");

        migrationBuilder.DropTable(
            name: "AspNetUsers");
    }
}
