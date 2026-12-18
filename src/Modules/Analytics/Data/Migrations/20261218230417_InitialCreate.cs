using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lms.Modules.Analytics.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "analytics");

            migrationBuilder.CreateTable(
                name: "CourseMetrics",
                schema: "analytics",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstructorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TotalEnrollments = table.Column<int>(type: "int", nullable: false),
                    TotalCompletions = table.Column<int>(type: "int", nullable: false),
                    TotalRevenue = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    TotalRefunds = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseMetrics", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DailyEnrollments",
                schema: "analytics",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DateKey = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EnrollmentCount = table.Column<int>(type: "int", nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DailyEnrollments", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LessonMetrics",
                schema: "analytics",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LessonId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StartedCount = table.Column<int>(type: "int", nullable: false),
                    CompletedCount = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LessonMetrics", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RatingDistributions",
                schema: "analytics",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Rating = table.Column<int>(type: "int", nullable: false),
                    Count = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RatingDistributions", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_course_metrics_instructor",
                schema: "analytics",
                table: "CourseMetrics",
                column: "InstructorId");

            migrationBuilder.CreateIndex(
                name: "ux_course_metrics_course",
                schema: "analytics",
                table: "CourseMetrics",
                column: "CourseId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_daily_enrollments_course",
                schema: "analytics",
                table: "DailyEnrollments",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "ix_daily_enrollments_date",
                schema: "analytics",
                table: "DailyEnrollments",
                column: "DateKey");

            migrationBuilder.CreateIndex(
                name: "ux_daily_enrollments_date_course",
                schema: "analytics",
                table: "DailyEnrollments",
                columns: new[] { "DateKey", "CourseId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_lesson_metrics_course_lesson",
                schema: "analytics",
                table: "LessonMetrics",
                columns: new[] { "CourseId", "LessonId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_rating_distributions_course_rating",
                schema: "analytics",
                table: "RatingDistributions",
                columns: new[] { "CourseId", "Rating" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CourseMetrics",
                schema: "analytics");

            migrationBuilder.DropTable(
                name: "DailyEnrollments",
                schema: "analytics");

            migrationBuilder.DropTable(
                name: "LessonMetrics",
                schema: "analytics");

            migrationBuilder.DropTable(
                name: "RatingDistributions",
                schema: "analytics");
        }
    }
}
