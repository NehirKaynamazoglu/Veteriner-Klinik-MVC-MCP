using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using VeterinerKlinik.Web.Data;

#nullable disable

namespace VeterinerKlinik.Web.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261210120000_RandevuDurumSirasi")]
public partial class RandevuDurumSirasi : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """UPDATE "Randevular" SET "Durum" = CASE "Durum" WHEN 2 THEN 4 WHEN 3 THEN 2 WHEN 4 THEN 3 ELSE "Durum" END WHERE "Durum" IN (2, 3, 4);""");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """UPDATE "Randevular" SET "Durum" = CASE "Durum" WHEN 2 THEN 3 WHEN 3 THEN 4 WHEN 4 THEN 2 ELSE "Durum" END WHERE "Durum" IN (2, 3, 4);""");
    }
}
