using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SanjeshP.Payeh.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddRegistrationForeignAndGpaFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "NationalCode",
                table: "ExamRegistrations",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(10)",
                oldMaxLength: 10);

            migrationBuilder.AddColumn<int>(
                name: "AdmissionQuotaId",
                table: "ExamRegistrations",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "EffectiveGpa",
                table: "ExamRegistrations",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ExamLanguageId",
                table: "ExamRegistrations",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FailedCount",
                table: "ExamRegistrations",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ForeignEducationPaymentCheckedAt",
                table: "ExamRegistrations",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ForeignEducationPaymentReference",
                table: "ExamRegistrations",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ForeignGraduationYear",
                table: "ExamRegistrations",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsEducatedAbroad",
                table: "ExamRegistrations",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsForeignEducationPaid",
                table: "ExamRegistrations",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsForeignNational",
                table: "ExamRegistrations",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsTopTwoPointFivePercentApplicant",
                table: "ExamRegistrations",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "TotalGpa",
                table: "ExamRegistrations",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExamRegistrations_AdmissionQuotaId",
                table: "ExamRegistrations",
                column: "AdmissionQuotaId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamRegistrations_ExamLanguageId",
                table: "ExamRegistrations",
                column: "ExamLanguageId");

            migrationBuilder.AddForeignKey(
                name: "FK_ExamRegistrations_Codes_AdmissionQuotaId",
                table: "ExamRegistrations",
                column: "AdmissionQuotaId",
                principalTable: "Codes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ExamRegistrations_Codes_ExamLanguageId",
                table: "ExamRegistrations",
                column: "ExamLanguageId",
                principalTable: "Codes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ExamRegistrations_Codes_AdmissionQuotaId",
                table: "ExamRegistrations");

            migrationBuilder.DropForeignKey(
                name: "FK_ExamRegistrations_Codes_ExamLanguageId",
                table: "ExamRegistrations");

            migrationBuilder.DropIndex(
                name: "IX_ExamRegistrations_AdmissionQuotaId",
                table: "ExamRegistrations");

            migrationBuilder.DropIndex(
                name: "IX_ExamRegistrations_ExamLanguageId",
                table: "ExamRegistrations");

            migrationBuilder.DropColumn(
                name: "AdmissionQuotaId",
                table: "ExamRegistrations");

            migrationBuilder.DropColumn(
                name: "EffectiveGpa",
                table: "ExamRegistrations");

            migrationBuilder.DropColumn(
                name: "ExamLanguageId",
                table: "ExamRegistrations");

            migrationBuilder.DropColumn(
                name: "FailedCount",
                table: "ExamRegistrations");

            migrationBuilder.DropColumn(
                name: "ForeignEducationPaymentCheckedAt",
                table: "ExamRegistrations");

            migrationBuilder.DropColumn(
                name: "ForeignEducationPaymentReference",
                table: "ExamRegistrations");

            migrationBuilder.DropColumn(
                name: "ForeignGraduationYear",
                table: "ExamRegistrations");

            migrationBuilder.DropColumn(
                name: "IsEducatedAbroad",
                table: "ExamRegistrations");

            migrationBuilder.DropColumn(
                name: "IsForeignEducationPaid",
                table: "ExamRegistrations");

            migrationBuilder.DropColumn(
                name: "IsForeignNational",
                table: "ExamRegistrations");

            migrationBuilder.DropColumn(
                name: "IsTopTwoPointFivePercentApplicant",
                table: "ExamRegistrations");

            migrationBuilder.DropColumn(
                name: "TotalGpa",
                table: "ExamRegistrations");

            migrationBuilder.AlterColumn<string>(
                name: "NationalCode",
                table: "ExamRegistrations",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20);
        }
    }
}
