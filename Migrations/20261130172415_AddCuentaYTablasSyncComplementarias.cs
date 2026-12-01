using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiPresupuesto_api.Migrations
{
    /// <inheritdoc />
    public partial class AddCuentaYTablasSyncComplementarias : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Transacciones_UsuarioId_Fecha",
                table: "Transacciones");

            migrationBuilder.DropIndex(
                name: "IX_Deudas_UsuarioId_Estado",
                table: "Deudas");

            migrationBuilder.AlterColumn<DateTime>(
                name: "UltimoLogin",
                table: "Usuarios",
                type: "timestamp without time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaCreacion",
                table: "Usuarios",
                type: "timestamp without time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedAt",
                table: "Transacciones",
                type: "timestamp without time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<decimal>(
                name: "Monto",
                table: "Transacciones",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric");

            migrationBuilder.AlterColumn<DateTime>(
                name: "Fecha",
                table: "Transacciones",
                type: "timestamp without time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AddColumn<string>(
                name: "Cuenta",
                table: "Transacciones",
                type: "character varying(120)",
                maxLength: 120,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "DeudaId",
                table: "Transacciones",
                type: "uuid",
                nullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedAt",
                table: "PresupuestosMensuales",
                type: "timestamp without time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<decimal>(
                name: "MetaAhorro",
                table: "PresupuestosMensuales",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric");

            migrationBuilder.AlterColumn<decimal>(
                name: "IngresoEstimado",
                table: "PresupuestosMensuales",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric");

            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedAt",
                table: "PagosRecurrentes",
                type: "timestamp without time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<decimal>(
                name: "Monto",
                table: "PagosRecurrentes",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric");

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "PagosRecurrentes",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedAt",
                table: "Deudas",
                type: "timestamp without time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.CreateTable(
                name: "CuentasFinancieras",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uuid", nullable: false),
                    Nombre = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Tipo = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SaldoInicial = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Icono = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CuentasFinancieras", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Transacciones_DeudaId",
                table: "Transacciones",
                column: "DeudaId");

            migrationBuilder.CreateIndex(
                name: "IX_Transacciones_UsuarioId_IsDeleted_Fecha",
                table: "Transacciones",
                columns: new[] { "UsuarioId", "IsDeleted", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_PagosRecurrentes_UsuarioId_Activo_IsDeleted",
                table: "PagosRecurrentes",
                columns: new[] { "UsuarioId", "Activo", "IsDeleted" });

            migrationBuilder.CreateIndex(
                name: "IX_Deudas_UsuarioId_IsDeleted_Estado",
                table: "Deudas",
                columns: new[] { "UsuarioId", "IsDeleted", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_CuentasFinancieras_UsuarioId_IsDeleted",
                table: "CuentasFinancieras",
                columns: new[] { "UsuarioId", "IsDeleted" });

            migrationBuilder.AddForeignKey(
                name: "FK_Transacciones_Deudas_DeudaId",
                table: "Transacciones",
                column: "DeudaId",
                principalTable: "Deudas",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Transacciones_Deudas_DeudaId",
                table: "Transacciones");

            migrationBuilder.DropTable(
                name: "CuentasFinancieras");

            migrationBuilder.DropIndex(
                name: "IX_Transacciones_DeudaId",
                table: "Transacciones");

            migrationBuilder.DropIndex(
                name: "IX_Transacciones_UsuarioId_IsDeleted_Fecha",
                table: "Transacciones");

            migrationBuilder.DropIndex(
                name: "IX_PagosRecurrentes_UsuarioId_Activo_IsDeleted",
                table: "PagosRecurrentes");

            migrationBuilder.DropIndex(
                name: "IX_Deudas_UsuarioId_IsDeleted_Estado",
                table: "Deudas");

            migrationBuilder.DropColumn(
                name: "Cuenta",
                table: "Transacciones");

            migrationBuilder.DropColumn(
                name: "DeudaId",
                table: "Transacciones");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "PagosRecurrentes");

            migrationBuilder.AlterColumn<DateTime>(
                name: "UltimoLogin",
                table: "Usuarios",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp without time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaCreacion",
                table: "Usuarios",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp without time zone");

            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedAt",
                table: "Transacciones",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp without time zone");

            migrationBuilder.AlterColumn<decimal>(
                name: "Monto",
                table: "Transacciones",
                type: "numeric",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AlterColumn<DateTime>(
                name: "Fecha",
                table: "Transacciones",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp without time zone");

            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedAt",
                table: "PresupuestosMensuales",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp without time zone");

            migrationBuilder.AlterColumn<decimal>(
                name: "MetaAhorro",
                table: "PresupuestosMensuales",
                type: "numeric",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AlterColumn<decimal>(
                name: "IngresoEstimado",
                table: "PresupuestosMensuales",
                type: "numeric",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedAt",
                table: "PagosRecurrentes",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp without time zone");

            migrationBuilder.AlterColumn<decimal>(
                name: "Monto",
                table: "PagosRecurrentes",
                type: "numeric",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedAt",
                table: "Deudas",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp without time zone");

            migrationBuilder.CreateIndex(
                name: "IX_Transacciones_UsuarioId_Fecha",
                table: "Transacciones",
                columns: new[] { "UsuarioId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_Deudas_UsuarioId_Estado",
                table: "Deudas",
                columns: new[] { "UsuarioId", "Estado" });
        }
    }
}
