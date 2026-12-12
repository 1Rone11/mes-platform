using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace MesApi.Migrations
{
    /// <inheritdoc />
    public partial class InitialSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "base_line",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    workshop_id = table.Column<int>(type: "integer", nullable: false),
                    code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("base_line_pkey", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "base_part",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    part_no = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    part_name = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    spec = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    unit = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false, defaultValueSql: "'PCS'::character varying"),
                    safety_stock = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    created_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("base_part_pkey", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "work_order",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    order_no = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    part_id = table.Column<int>(type: "integer", nullable: false),
                    line_id = table.Column<int>(type: "integer", nullable: false),
                    plan_qty = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    plan_start = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    plan_end = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("work_order_pkey", x => x.id);
                    table.ForeignKey(
                        name: "work_order_line_id_fkey",
                        column: x => x.line_id,
                        principalTable: "base_line",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "work_order_part_id_fkey",
                        column: x => x.part_id,
                        principalTable: "base_part",
                        principalColumn: "id");
                });

            migrationBuilder.CreateIndex(
                name: "base_line_code_key",
                table: "base_line",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "base_part_part_no_key",
                table: "base_part",
                column: "part_no",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_work_order_line_id",
                table: "work_order",
                column: "line_id");

            migrationBuilder.CreateIndex(
                name: "IX_work_order_part_id",
                table: "work_order",
                column: "part_id");

            migrationBuilder.CreateIndex(
                name: "work_order_order_no_key",
                table: "work_order",
                column: "order_no",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "work_order");

            migrationBuilder.DropTable(
                name: "base_line");

            migrationBuilder.DropTable(
                name: "base_part");
        }
    }
}
