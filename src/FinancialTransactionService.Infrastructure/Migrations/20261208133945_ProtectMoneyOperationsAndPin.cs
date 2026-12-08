using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FinancialTransactionService.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ProtectMoneyOperationsAndPin : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_transactions_AccountId",
                schema: "public",
                table: "transactions"
            );

            migrationBuilder.DropIndex(
                name: "IX_transactions_AccountId_Timestamp",
                schema: "public",
                table: "transactions"
            );

            migrationBuilder.RenameColumn(
                name: "PinCode",
                schema: "public",
                table: "accounts",
                newName: "PinHash"
            );

            migrationBuilder.AddColumn<Guid>(
                name: "OperationId",
                schema: "public",
                table: "transactions",
                type: "uuid",
                nullable: true
            );

            migrationBuilder.AlterColumn<string>(
                name: "PinHash",
                schema: "public",
                table: "accounts",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(4)",
                oldMaxLength: 4,
                oldNullable: true
            );

            migrationBuilder.CreateTable(
                name: "money_operations",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<string>(
                        type: "character varying(32)",
                        maxLength: 32,
                        nullable: false
                    ),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReceiverId = table.Column<Guid>(type: "uuid", nullable: true),
                    Amount = table.Column<decimal>(
                        type: "numeric(18,2)",
                        precision: 18,
                        scale: 2,
                        nullable: false
                    ),
                    Timestamp = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_money_operations", x => x.Id);
                }
            );

            migrationBuilder.CreateIndex(
                name: "IX_transactions_AccountId_Timestamp_Id",
                schema: "public",
                table: "transactions",
                columns: new[] { "AccountId", "Timestamp", "Id" },
                descending: new[] { false, true, true }
            );

            migrationBuilder.CreateIndex(
                name: "IX_transactions_OperationId",
                schema: "public",
                table: "transactions",
                column: "OperationId"
            );

            migrationBuilder.AddForeignKey(
                name: "FK_transactions_money_operations_OperationId",
                schema: "public",
                table: "transactions",
                column: "OperationId",
                principalSchema: "public",
                principalTable: "money_operations",
                principalColumn: "Id"
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM public.money_operations)
                       OR EXISTS (SELECT 1 FROM public.accounts WHERE length("PinHash") > 4) THEN
                        RAISE EXCEPTION 'Restore the pre-upgrade backup to roll back processed operations or PIN hashes.';
                    END IF;
                END $$;
                """
            );

            migrationBuilder.DropForeignKey(
                name: "FK_transactions_money_operations_OperationId",
                schema: "public",
                table: "transactions"
            );

            migrationBuilder.DropTable(name: "money_operations", schema: "public");

            migrationBuilder.DropIndex(
                name: "IX_transactions_AccountId_Timestamp_Id",
                schema: "public",
                table: "transactions"
            );

            migrationBuilder.DropIndex(
                name: "IX_transactions_OperationId",
                schema: "public",
                table: "transactions"
            );

            migrationBuilder.DropColumn(
                name: "OperationId",
                schema: "public",
                table: "transactions"
            );

            migrationBuilder.AlterColumn<string>(
                name: "PinHash",
                schema: "public",
                table: "accounts",
                type: "character varying(4)",
                maxLength: 4,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(64)",
                oldMaxLength: 64,
                oldNullable: true
            );
            migrationBuilder.RenameColumn(
                name: "PinHash",
                schema: "public",
                table: "accounts",
                newName: "PinCode"
            );

            migrationBuilder.CreateIndex(
                name: "IX_transactions_AccountId",
                schema: "public",
                table: "transactions",
                column: "AccountId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_transactions_AccountId_Timestamp",
                schema: "public",
                table: "transactions",
                columns: new[] { "AccountId", "Timestamp" },
                descending: new bool[0]
            );
        }
    }
}
