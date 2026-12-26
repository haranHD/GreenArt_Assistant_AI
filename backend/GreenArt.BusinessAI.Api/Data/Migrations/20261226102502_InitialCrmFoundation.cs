using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GreenArt.BusinessAI.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCrmFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_OrganizationMembers_OrganizationId_Id",
                table: "OrganizationMembers",
                columns: new[] { "OrganizationId", "Id" });

            migrationBuilder.CreateTable(
                name: "Customers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Version = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreationOperationId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestHash = table.Column<string>(type: "text", nullable: false),
                    FullName = table.Column<string>(type: "text", nullable: false),
                    PhoneNumber = table.Column<string>(type: "text", nullable: false),
                    NormalizedPhoneNumber = table.Column<string>(type: "text", nullable: false),
                    AlternatePhoneNumber = table.Column<string>(type: "text", nullable: true),
                    NormalizedAlternatePhoneNumber = table.Column<string>(type: "text", nullable: true),
                    Email = table.Column<string>(type: "text", nullable: true),
                    Address = table.Column<string>(type: "text", nullable: true),
                    PreferredLanguage = table.Column<string>(type: "text", nullable: true),
                    CustomerSource = table.Column<string>(type: "text", nullable: true),
                    Status = table.Column<string>(type: "text", nullable: false),
                    AssignedMemberId = table.Column<Guid>(type: "uuid", nullable: true),
                    ArchivedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Customers", x => x.Id);
                    table.UniqueConstraint("AK_Customers_OrganizationId_Id", x => new { x.OrganizationId, x.Id });
                    table.CheckConstraint("CK_Contact", " length(trim(\"FullName\")) BETWEEN 1 AND 200 AND \"NormalizedPhoneNumber\" ~ '^[+][1-9][0-9]{7,14}$' ");
                    table.CheckConstraint("CK_Status", " \"Status\" IN ('New','Contacted','Interested','SiteVisitScheduled','Negotiation','ClosedWon','ClosedLost','Inactive') ");
                    table.ForeignKey(
                        name: "FK_Customers_BusinessUsers_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "BusinessUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Customers_OrganizationMembers_OrganizationId_AssignedMember~",
                        columns: x => new { x.OrganizationId, x.AssignedMemberId },
                        principalTable: "OrganizationMembers",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Customers_Organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CustomerActivities",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActivityType = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerActivities", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CustomerActivities_BusinessUsers_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "BusinessUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CustomerActivities_Customers_OrganizationId_CustomerId",
                        columns: x => new { x.OrganizationId, x.CustomerId },
                        principalTable: "Customers",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CustomerFollowUps",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Version = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssignedMemberId = table.Column<Guid>(type: "uuid", nullable: false),
                    FollowUpType = table.Column<string>(type: "text", nullable: false),
                    Title = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: true),
                    ScheduledAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerFollowUps", x => x.Id);
                    table.CheckConstraint("CK_FollowStatus", " \"Status\" IN ('Pending','Completed','Cancelled') AND (\"Status\"='Completed')=(\"CompletedAt\" IS NOT NULL) ");
                    table.CheckConstraint("CK_FollowUpType", " \"FollowUpType\" IN ('PhoneCall','Meeting','SiteVisit','WhatsApp','Email','Other') ");
                    table.ForeignKey(
                        name: "FK_CustomerFollowUps_BusinessUsers_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "BusinessUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CustomerFollowUps_Customers_OrganizationId_CustomerId",
                        columns: x => new { x.OrganizationId, x.CustomerId },
                        principalTable: "Customers",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CustomerFollowUps_OrganizationMembers_OrganizationId_Assign~",
                        columns: x => new { x.OrganizationId, x.AssignedMemberId },
                        principalTable: "OrganizationMembers",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CustomerRequirements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Version = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    PropertyType = table.Column<string>(type: "text", nullable: false),
                    TransactionType = table.Column<string>(type: "text", nullable: false),
                    PreferredLocation = table.Column<string>(type: "text", nullable: false),
                    MinimumBudget = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    MaximumBudget = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    MinimumArea = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    MaximumArea = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    AreaUnit = table.Column<string>(type: "text", nullable: true),
                    Notes = table.Column<string>(type: "text", nullable: true),
                    ArchivedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerRequirements", x => x.Id);
                    table.CheckConstraint("CK_AreaUnit", " \"AreaUnit\" IN ('SquareFeet','Cent','Acre','SquareMeter') ");
                    table.CheckConstraint("CK_PropertyType", " \"PropertyType\" IN ('ResidentialLand','AgriculturalLand','CommercialLand','IndividualHouse','Apartment','CommercialBuilding','Other') ");
                    table.CheckConstraint("CK_Ranges", "(\"MinimumBudget\" >= 0 AND \"MaximumBudget\" >= 0 AND \"MinimumBudget\" <= \"MaximumBudget\")\nAND (\"MinimumArea\" >= 0 AND \"MaximumArea\" >= 0 AND \"MinimumArea\" <= \"MaximumArea\")\nAND (\"AreaUnit\" IS NOT NULL OR (\"MinimumArea\" IS NULL AND \"MaximumArea\" IS NULL))");
                    table.CheckConstraint("CK_TransactionType", " \"TransactionType\" IN ('Buy','Sell','Rent','Lease') ");
                    table.ForeignKey(
                        name: "FK_CustomerRequirements_Customers_OrganizationId_CustomerId",
                        columns: x => new { x.OrganizationId, x.CustomerId },
                        principalTable: "Customers",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerActivities_CreatedByUserId",
                table: "CustomerActivities",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerActivities_OrganizationId_CustomerId_CreatedAt",
                table: "CustomerActivities",
                columns: new[] { "OrganizationId", "CustomerId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerFollowUps_CreatedByUserId",
                table: "CustomerFollowUps",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerFollowUps_OrganizationId_AssignedMemberId_Status_Sc~",
                table: "CustomerFollowUps",
                columns: new[] { "OrganizationId", "AssignedMemberId", "Status", "ScheduledAt" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerFollowUps_OrganizationId_CustomerId",
                table: "CustomerFollowUps",
                columns: new[] { "OrganizationId", "CustomerId" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerFollowUps_OrganizationId_Status_ScheduledAt",
                table: "CustomerFollowUps",
                columns: new[] { "OrganizationId", "Status", "ScheduledAt" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerRequirements_OrganizationId_CustomerId",
                table: "CustomerRequirements",
                columns: new[] { "OrganizationId", "CustomerId" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerRequirements_OrganizationId_PropertyType_MaximumBud~",
                table: "CustomerRequirements",
                columns: new[] { "OrganizationId", "PropertyType", "MaximumBudget" });

            migrationBuilder.CreateIndex(
                name: "IX_Customers_CreatedByUserId",
                table: "Customers",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Customers_OrganizationId_ArchivedAt",
                table: "Customers",
                columns: new[] { "OrganizationId", "ArchivedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Customers_OrganizationId_AssignedMemberId",
                table: "Customers",
                columns: new[] { "OrganizationId", "AssignedMemberId" });

            migrationBuilder.CreateIndex(
                name: "IX_Customers_OrganizationId_CreatedAt",
                table: "Customers",
                columns: new[] { "OrganizationId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Customers_OrganizationId_CreationOperationId",
                table: "Customers",
                columns: new[] { "OrganizationId", "CreationOperationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Customers_OrganizationId_NormalizedAlternatePhoneNumber",
                table: "Customers",
                columns: new[] { "OrganizationId", "NormalizedAlternatePhoneNumber" });

            migrationBuilder.CreateIndex(
                name: "IX_Customers_OrganizationId_NormalizedPhoneNumber",
                table: "Customers",
                columns: new[] { "OrganizationId", "NormalizedPhoneNumber" });

            migrationBuilder.CreateIndex(
                name: "IX_Customers_OrganizationId_Status",
                table: "Customers",
                columns: new[] { "OrganizationId", "Status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CustomerActivities");

            migrationBuilder.DropTable(
                name: "CustomerFollowUps");

            migrationBuilder.DropTable(
                name: "CustomerRequirements");

            migrationBuilder.DropTable(
                name: "Customers");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_OrganizationMembers_OrganizationId_Id",
                table: "OrganizationMembers");
        }
    }
}
