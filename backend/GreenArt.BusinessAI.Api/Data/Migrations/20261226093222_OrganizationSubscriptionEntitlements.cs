using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GreenArt.BusinessAI.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class OrganizationSubscriptionEntitlements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:btree_gist", ",,");

            migrationBuilder.CreateTable(
                name: "SubscriptionPlans",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    PackageKey = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    PriceMinorUnits = table.Column<long>(type: "bigint", nullable: false),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    DurationMonths = table.Column<int>(type: "integer", nullable: false),
                    MaxTeamMembers = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    PublishedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubscriptionPlans", x => x.Id);
                    table.CheckConstraint("CK_PlanTerms", "\"PriceMinorUnits\" >= 0 AND \"PriceMinorUnits\" <= 9007199254740991 AND \"Version\" > 0\nAND \"DurationMonths\" = 3 AND \"MaxTeamMembers\" >= 1 AND \"Currency\" ~ '^[A-Z]{3}$'\nAND length(trim(\"Name\")) > 0 AND length(trim(\"Code\")) > 0 AND length(trim(\"PackageKey\")) > 0\nAND (NOT \"IsActive\" OR \"PublishedAt\" IS NOT NULL)");
                });

            migrationBuilder.CreateTable(
                name: "PlanEntitlements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SubscriptionPlanId = table.Column<Guid>(type: "uuid", nullable: false),
                    FeatureKey = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    IsEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    UsageLimit = table.Column<long>(type: "bigint", nullable: true),
                    UsagePeriod = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlanEntitlements", x => x.Id);
                    table.CheckConstraint("CK_Allowance", "(\"UsageLimit\" IS NULL AND \"UsagePeriod\" IS NULL) OR\n(\"UsageLimit\" IS NOT NULL AND \"UsageLimit\" BETWEEN 0 AND 9007199254740991\n AND \"UsagePeriod\" IS NOT NULL AND \"UsagePeriod\" IN ('CalendarMonth','SubscriptionTerm'))");
                    table.ForeignKey(
                        name: "FK_PlanEntitlements_SubscriptionPlans_SubscriptionPlanId",
                        column: x => x.SubscriptionPlanId,
                        principalTable: "SubscriptionPlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Subscriptions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    SubscriptionPlanId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    GrantSource = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    StartsAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ActivatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CancelledAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    SuspendedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Subscriptions", x => x.Id);
                    table.UniqueConstraint("AK_Subscriptions_OrganizationId_Id", x => new { x.OrganizationId, x.Id });
                    table.CheckConstraint("CK_SubscriptionWindow", "\"Status\" IN ('PendingActivation','Active','Expired','Suspended','Cancelled')\nAND ((\"Status\" IN ('PendingActivation','Cancelled') AND \"StartsAt\" IS NULL AND \"ExpiresAt\" IS NULL)\n  OR (\"StartsAt\" IS NOT NULL AND \"ExpiresAt\" IS NOT NULL AND \"ExpiresAt\" > \"StartsAt\" AND \"ActivatedAt\" IS NOT NULL))");
                    table.ForeignKey(
                        name: "FK_Subscriptions_Organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Subscriptions_SubscriptionPlans_SubscriptionPlanId",
                        column: x => x.SubscriptionPlanId,
                        principalTable: "SubscriptionPlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FeatureUsageEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SubscriptionId = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    FeatureKey = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Quantity = table.Column<long>(type: "bigint", nullable: false),
                    OperationId = table.Column<Guid>(type: "uuid", nullable: false),
                    PeriodStartsAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    PeriodEndsAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeatureUsageEvents", x => x.Id);
                    table.CheckConstraint("CK_Usage", "\"Quantity\" > 0 AND \"PeriodStartsAt\" <= \"CreatedAt\" AND \"CreatedAt\" < \"PeriodEndsAt\"");
                    table.ForeignKey(
                        name: "FK_FeatureUsageEvents_Subscriptions_OrganizationId_Subscriptio~",
                        columns: x => new { x.OrganizationId, x.SubscriptionId },
                        principalTable: "Subscriptions",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FeatureUsageEvents_OrganizationId_OperationId",
                table: "FeatureUsageEvents",
                columns: new[] { "OrganizationId", "OperationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FeatureUsageEvents_OrganizationId_SubscriptionId_FeatureKey~",
                table: "FeatureUsageEvents",
                columns: new[] { "OrganizationId", "SubscriptionId", "FeatureKey", "PeriodStartsAt" });

            migrationBuilder.CreateIndex(
                name: "IX_PlanEntitlements_SubscriptionPlanId_FeatureKey",
                table: "PlanEntitlements",
                columns: new[] { "SubscriptionPlanId", "FeatureKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SubscriptionPlans_Code",
                table: "SubscriptionPlans",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SubscriptionPlans_PackageKey_Version",
                table: "SubscriptionPlans",
                columns: new[] { "PackageKey", "Version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Subscriptions_SubscriptionPlanId",
                table: "Subscriptions",
                column: "SubscriptionPlanId");
            migrationBuilder.Sql("""
                ALTER TABLE "Subscriptions" ADD CONSTRAINT "EX_SubscriptionPeriods"
                EXCLUDE USING gist ("OrganizationId" WITH =, tstzrange("StartsAt","ExpiresAt",'[)') WITH &&)
                WHERE ("Status" IN ('Active','Suspended','Expired'));

                CREATE FUNCTION greenart_plan_lock() RETURNS trigger LANGUAGE plpgsql AS $guard$
                BEGIN
                  IF TG_TABLE_NAME = 'SubscriptionPlans' THEN
                    IF OLD."PublishedAt" IS NOT NULL AND (TG_OP = 'DELETE' OR
                      (to_jsonb(OLD) - 'IsActive' - 'UpdatedAt') IS DISTINCT FROM (to_jsonb(NEW) - 'IsActive' - 'UpdatedAt')) THEN
                      RAISE EXCEPTION 'Published terms are immutable';
                    END IF;
                  ELSE
                    IF TG_OP = 'UPDATE' AND OLD."SubscriptionPlanId" <> NEW."SubscriptionPlanId" THEN
                      RAISE EXCEPTION 'Cannot move an entitlement';
                    END IF;
                    IF (SELECT "PublishedAt" FROM "SubscriptionPlans"
                        WHERE "Id" = COALESCE(NEW."SubscriptionPlanId", OLD."SubscriptionPlanId") FOR UPDATE) IS NOT NULL THEN
                      RAISE EXCEPTION 'Published benefits are immutable';
                    END IF;
                  END IF;
                  IF TG_OP = 'DELETE' THEN RETURN OLD; END IF;
                  RETURN NEW;
                END $guard$;
                CREATE TRIGGER immutable_plan BEFORE UPDATE OR DELETE ON "SubscriptionPlans"
                  FOR EACH ROW EXECUTE FUNCTION greenart_plan_lock();
                CREATE TRIGGER immutable_benefit BEFORE INSERT OR UPDATE OR DELETE ON "PlanEntitlements"
                  FOR EACH ROW EXECUTE FUNCTION greenart_plan_lock();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FeatureUsageEvents");

            migrationBuilder.DropTable(
                name: "PlanEntitlements");

            migrationBuilder.DropTable(
                name: "Subscriptions");

            migrationBuilder.DropTable(
                name: "SubscriptionPlans");

            migrationBuilder.Sql("DROP FUNCTION greenart_plan_lock()");
        }
    }
}
