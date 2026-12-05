using Identity.API.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Identity.API.Data.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261114223000_AddProfileProvisioning")]
public partial class AddProfileProvisioning : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "ProfileReady",
            table: "AspNetUsers",
            type: "INTEGER",
            nullable: false,
            defaultValue: true);

        migrationBuilder.CreateTable(
            name: "ProfileProvisioningOutbox",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                UserId = table.Column<string>(type: "TEXT", maxLength: 450, nullable: false),
                EventType = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                Payload = table.Column<string>(type: "TEXT", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                NextAttemptAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                PublishedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                Attempts = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_ProfileProvisioningOutbox", x => x.Id));

        migrationBuilder.CreateIndex(
            name: "IX_ProfileProvisioningOutbox_PublishedAtUtc_NextAttemptAtUtc",
            table: "ProfileProvisioningOutbox",
            columns: new[] { "PublishedAtUtc", "NextAttemptAtUtc" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "ProfileProvisioningOutbox");
        migrationBuilder.DropColumn(name: "ProfileReady", table: "AspNetUsers");
    }
}
