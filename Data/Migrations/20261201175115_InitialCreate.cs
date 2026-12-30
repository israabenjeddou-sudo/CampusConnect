using CampusConnect.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusConnect.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261201175115_InitialCreate")]
public partial class _20261201175115_InitialCreate : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            CREATE TABLE "AspNetRoles" (
                "Id" TEXT NOT NULL CONSTRAINT "PK_AspNetRoles" PRIMARY KEY,
                "Name" TEXT NULL,
                "NormalizedName" TEXT NULL,
                "ConcurrencyStamp" TEXT NULL
            );
            CREATE TABLE "AspNetUsers" (
                "Id" TEXT NOT NULL CONSTRAINT "PK_AspNetUsers" PRIMARY KEY,
                "FirstName" TEXT NOT NULL,
                "LastName" TEXT NOT NULL,
                "PhoneNumberDisplay" TEXT NULL,
                "CoachSpecialties" TEXT NULL,
                "CoachBio" TEXT NULL,
                "IsActive" INTEGER NOT NULL,
                "CreatedAtUtc" TEXT NOT NULL,
                "UserName" TEXT NULL,
                "NormalizedUserName" TEXT NULL,
                "Email" TEXT NULL,
                "NormalizedEmail" TEXT NULL,
                "EmailConfirmed" INTEGER NOT NULL,
                "PasswordHash" TEXT NULL,
                "SecurityStamp" TEXT NULL,
                "ConcurrencyStamp" TEXT NULL,
                "PhoneNumber" TEXT NULL,
                "PhoneNumberConfirmed" INTEGER NOT NULL,
                "TwoFactorEnabled" INTEGER NOT NULL,
                "LockoutEnd" TEXT NULL,
                "LockoutEnabled" INTEGER NOT NULL,
                "AccessFailedCount" INTEGER NOT NULL
            );
            CREATE TABLE "MembershipPlans" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_MembershipPlans" PRIMARY KEY AUTOINCREMENT,
                "Name" TEXT NOT NULL,
                "Description" TEXT NOT NULL,
                "MonthlyPrice" TEXT NOT NULL,
                "DurationDays" INTEGER NOT NULL,
                "IsActive" INTEGER NOT NULL
            );
            CREATE TABLE "AspNetRoleClaims" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_AspNetRoleClaims" PRIMARY KEY AUTOINCREMENT,
                "RoleId" TEXT NOT NULL,
                "ClaimType" TEXT NULL,
                "ClaimValue" TEXT NULL,
                CONSTRAINT "FK_AspNetRoleClaims_AspNetRoles_RoleId" FOREIGN KEY ("RoleId") REFERENCES "AspNetRoles" ("Id") ON DELETE CASCADE
            );
            CREATE TABLE "AspNetUserClaims" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_AspNetUserClaims" PRIMARY KEY AUTOINCREMENT,
                "UserId" TEXT NOT NULL,
                "ClaimType" TEXT NULL,
                "ClaimValue" TEXT NULL,
                CONSTRAINT "FK_AspNetUserClaims_AspNetUsers_UserId" FOREIGN KEY ("UserId") REFERENCES "AspNetUsers" ("Id") ON DELETE CASCADE
            );
            CREATE TABLE "AspNetUserLogins" (
                "LoginProvider" TEXT NOT NULL,
                "ProviderKey" TEXT NOT NULL,
                "ProviderDisplayName" TEXT NULL,
                "UserId" TEXT NOT NULL,
                CONSTRAINT "PK_AspNetUserLogins" PRIMARY KEY ("LoginProvider", "ProviderKey"),
                CONSTRAINT "FK_AspNetUserLogins_AspNetUsers_UserId" FOREIGN KEY ("UserId") REFERENCES "AspNetUsers" ("Id") ON DELETE CASCADE
            );
            CREATE TABLE "AspNetUserRoles" (
                "UserId" TEXT NOT NULL,
                "RoleId" TEXT NOT NULL,
                CONSTRAINT "PK_AspNetUserRoles" PRIMARY KEY ("UserId", "RoleId"),
                CONSTRAINT "FK_AspNetUserRoles_AspNetRoles_RoleId" FOREIGN KEY ("RoleId") REFERENCES "AspNetRoles" ("Id") ON DELETE CASCADE,
                CONSTRAINT "FK_AspNetUserRoles_AspNetUsers_UserId" FOREIGN KEY ("UserId") REFERENCES "AspNetUsers" ("Id") ON DELETE CASCADE
            );
            CREATE TABLE "AspNetUserTokens" (
                "UserId" TEXT NOT NULL,
                "LoginProvider" TEXT NOT NULL,
                "Name" TEXT NOT NULL,
                "Value" TEXT NULL,
                CONSTRAINT "PK_AspNetUserTokens" PRIMARY KEY ("UserId", "LoginProvider", "Name"),
                CONSTRAINT "FK_AspNetUserTokens_AspNetUsers_UserId" FOREIGN KEY ("UserId") REFERENCES "AspNetUsers" ("Id") ON DELETE CASCADE
            );
            CREATE TABLE "SportsSessions" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_SportsSessions" PRIMARY KEY AUTOINCREMENT,
                "Title" TEXT NOT NULL,
                "Category" TEXT NOT NULL,
                "Description" TEXT NOT NULL,
                "StartsAtUtc" TEXT NOT NULL,
                "DurationMinutes" INTEGER NOT NULL,
                "Room" TEXT NOT NULL,
                "Capacity" INTEGER NOT NULL,
                "CoachId" TEXT NOT NULL,
                "IsCancelled" INTEGER NOT NULL,
                CONSTRAINT "FK_SportsSessions_AspNetUsers_CoachId" FOREIGN KEY ("CoachId") REFERENCES "AspNetUsers" ("Id") ON DELETE RESTRICT
            );
            CREATE TABLE "UserNotifications" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_UserNotifications" PRIMARY KEY AUTOINCREMENT,
                "UserId" TEXT NOT NULL,
                "Title" TEXT NOT NULL,
                "Message" TEXT NOT NULL,
                "Link" TEXT NULL,
                "CreatedAtUtc" TEXT NOT NULL,
                "ReadAtUtc" TEXT NULL,
                CONSTRAINT "FK_UserNotifications_AspNetUsers_UserId" FOREIGN KEY ("UserId") REFERENCES "AspNetUsers" ("Id") ON DELETE CASCADE
            );
            CREATE TABLE "MemberSubscriptions" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_MemberSubscriptions" PRIMARY KEY AUTOINCREMENT,
                "MemberId" TEXT NOT NULL,
                "PlanId" INTEGER NOT NULL,
                "StartsAtUtc" TEXT NOT NULL,
                "ExpiresAtUtc" TEXT NOT NULL,
                "Status" INTEGER NOT NULL,
                CONSTRAINT "FK_MemberSubscriptions_AspNetUsers_MemberId" FOREIGN KEY ("MemberId") REFERENCES "AspNetUsers" ("Id") ON DELETE RESTRICT,
                CONSTRAINT "FK_MemberSubscriptions_MembershipPlans_PlanId" FOREIGN KEY ("PlanId") REFERENCES "MembershipPlans" ("Id") ON DELETE CASCADE
            );
            CREATE TABLE "Reservations" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_Reservations" PRIMARY KEY AUTOINCREMENT,
                "SessionId" INTEGER NOT NULL,
                "MemberId" TEXT NOT NULL,
                "ReservedAtUtc" TEXT NOT NULL,
                "Status" INTEGER NOT NULL,
                "AttendanceMarkedAtUtc" TEXT NULL,
                "AttendanceMarkedById" TEXT NULL,
                CONSTRAINT "FK_Reservations_AspNetUsers_AttendanceMarkedById" FOREIGN KEY ("AttendanceMarkedById") REFERENCES "AspNetUsers" ("Id") ON DELETE SET NULL,
                CONSTRAINT "FK_Reservations_AspNetUsers_MemberId" FOREIGN KEY ("MemberId") REFERENCES "AspNetUsers" ("Id") ON DELETE RESTRICT,
                CONSTRAINT "FK_Reservations_SportsSessions_SessionId" FOREIGN KEY ("SessionId") REFERENCES "SportsSessions" ("Id") ON DELETE CASCADE
            );
            CREATE TABLE "Payments" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_Payments" PRIMARY KEY AUTOINCREMENT,
                "MemberId" TEXT NOT NULL,
                "SubscriptionId" INTEGER NULL,
                "Amount" TEXT NOT NULL,
                "Method" INTEGER NOT NULL,
                "PaidAtUtc" TEXT NOT NULL,
                "Reference" TEXT NOT NULL,
                "Note" TEXT NULL,
                "RecordedById" TEXT NULL,
                CONSTRAINT "FK_Payments_AspNetUsers_MemberId" FOREIGN KEY ("MemberId") REFERENCES "AspNetUsers" ("Id") ON DELETE RESTRICT,
                CONSTRAINT "FK_Payments_AspNetUsers_RecordedById" FOREIGN KEY ("RecordedById") REFERENCES "AspNetUsers" ("Id") ON DELETE SET NULL,
                CONSTRAINT "FK_Payments_MemberSubscriptions_SubscriptionId" FOREIGN KEY ("SubscriptionId") REFERENCES "MemberSubscriptions" ("Id")
            );
            CREATE INDEX "IX_AspNetRoleClaims_RoleId" ON "AspNetRoleClaims" ("RoleId");
            CREATE UNIQUE INDEX "RoleNameIndex" ON "AspNetRoles" ("NormalizedName");
            CREATE INDEX "IX_AspNetUserClaims_UserId" ON "AspNetUserClaims" ("UserId");
            CREATE INDEX "IX_AspNetUserLogins_UserId" ON "AspNetUserLogins" ("UserId");
            CREATE INDEX "IX_AspNetUserRoles_RoleId" ON "AspNetUserRoles" ("RoleId");
            CREATE INDEX "EmailIndex" ON "AspNetUsers" ("NormalizedEmail");
            CREATE UNIQUE INDEX "UserNameIndex" ON "AspNetUsers" ("NormalizedUserName");
            CREATE INDEX "IX_MemberSubscriptions_MemberId" ON "MemberSubscriptions" ("MemberId");
            CREATE INDEX "IX_MemberSubscriptions_PlanId" ON "MemberSubscriptions" ("PlanId");
            CREATE INDEX "IX_Payments_MemberId" ON "Payments" ("MemberId");
            CREATE INDEX "IX_Payments_RecordedById" ON "Payments" ("RecordedById");
            CREATE INDEX "IX_Payments_SubscriptionId" ON "Payments" ("SubscriptionId");
            CREATE INDEX "IX_Reservations_AttendanceMarkedById" ON "Reservations" ("AttendanceMarkedById");
            CREATE INDEX "IX_Reservations_MemberId" ON "Reservations" ("MemberId");
            CREATE UNIQUE INDEX "IX_Reservations_SessionId_MemberId" ON "Reservations" ("SessionId", "MemberId");
            CREATE INDEX "IX_SportsSessions_CoachId" ON "SportsSessions" ("CoachId");
            CREATE INDEX "IX_UserNotifications_UserId" ON "UserNotifications" ("UserId");
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            DROP TABLE "Payments";
            DROP TABLE "Reservations";
            DROP TABLE "UserNotifications";
            DROP TABLE "MemberSubscriptions";
            DROP TABLE "SportsSessions";
            DROP TABLE "AspNetRoleClaims";
            DROP TABLE "AspNetUserClaims";
            DROP TABLE "AspNetUserLogins";
            DROP TABLE "AspNetUserRoles";
            DROP TABLE "AspNetUserTokens";
            DROP TABLE "MembershipPlans";
            DROP TABLE "AspNetRoles";
            DROP TABLE "AspNetUsers";
            """);
    }
}
