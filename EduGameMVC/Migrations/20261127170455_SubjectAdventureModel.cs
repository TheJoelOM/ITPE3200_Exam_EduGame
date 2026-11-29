using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduGameMVC.Migrations;

public partial class SubjectAdventureModel : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Adventures",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false).Annotation("Sqlite:Autoincrement", true),
                Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                OwnerId = table.Column<string>(type: "TEXT", nullable: true),
                IsShared = table.Column<bool>(type: "INTEGER", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_Adventures", x => x.Id));

        migrationBuilder.CreateTable(
            name: "Subjects",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false).Annotation("Sqlite:Autoincrement", true),
                Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                OwnerId = table.Column<string>(type: "TEXT", nullable: true),
                IsShared = table.Column<bool>(type: "INTEGER", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_Subjects", x => x.Id));

        // Keep the old question text and ownership long enough to map every row to a Subject.
        migrationBuilder.AddColumn<int>(name: "SubjectId", table: "Questions", type: "INTEGER", nullable: true);
        migrationBuilder.Sql(@"
            INSERT INTO Subjects (Name, OwnerId, IsShared)
            SELECT
                CASE WHEN lower(trim(Subject)) = 'datasikkerhet' THEN 'Datasikkerhet'
                     ELSE coalesce(nullif(trim(Subject), ''), 'Uncategorized') END,
                CASE WHEN lower(trim(Subject)) = 'datasikkerhet' THEN NULL ELSE OwnerId END,
                CASE WHEN lower(trim(Subject)) = 'datasikkerhet' THEN 1 ELSE 0 END
            FROM Questions
            GROUP BY
                lower(CASE WHEN lower(trim(Subject)) = 'datasikkerhet' THEN 'Datasikkerhet'
                           ELSE coalesce(nullif(trim(Subject), ''), 'Uncategorized') END),
                CASE WHEN lower(trim(Subject)) = 'datasikkerhet' THEN NULL ELSE OwnerId END;

            UPDATE Questions
            SET SubjectId = (
                SELECT Subjects.Id FROM Subjects
                WHERE lower(Subjects.Name) = lower(
                    CASE WHEN lower(trim(Questions.Subject)) = 'datasikkerhet' THEN 'Datasikkerhet'
                         ELSE coalesce(nullif(trim(Questions.Subject), ''), 'Uncategorized') END)
                  AND ((lower(trim(Questions.Subject)) = 'datasikkerhet' AND Subjects.IsShared = 1)
                       OR (lower(trim(Questions.Subject)) <> 'datasikkerhet' AND Subjects.OwnerId IS Questions.OwnerId))
                LIMIT 1
            );
        ");

        migrationBuilder.AlterColumn<int>(name: "SubjectId", table: "Questions", type: "INTEGER", nullable: false,
            oldClrType: typeof(int), oldType: "INTEGER", oldNullable: true);

        migrationBuilder.CreateTable(
            name: "AdventureSubjects",
            columns: table => new
            {
                AdventureId = table.Column<int>(type: "INTEGER", nullable: false),
                SubjectId = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AdventureSubjects", x => new { x.AdventureId, x.SubjectId });
                table.ForeignKey("FK_AdventureSubjects_Adventures_AdventureId", x => x.AdventureId, "Adventures", "Id", onDelete: ReferentialAction.Cascade);
                table.ForeignKey("FK_AdventureSubjects_Subjects_SubjectId", x => x.SubjectId, "Subjects", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.DropColumn(name: "OwnerId", table: "Questions");
        migrationBuilder.DropColumn(name: "Subject", table: "Questions");
        migrationBuilder.CreateIndex(name: "IX_Questions_SubjectId", table: "Questions", column: "SubjectId");
        migrationBuilder.CreateIndex(name: "IX_AdventureSubjects_SubjectId", table: "AdventureSubjects", column: "SubjectId");
        migrationBuilder.AddForeignKey(name: "FK_Questions_Subjects_SubjectId", table: "Questions", column: "SubjectId", principalTable: "Subjects", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(name: "FK_Questions_Subjects_SubjectId", table: "Questions");
        migrationBuilder.AddColumn<string>(name: "Subject", table: "Questions", type: "TEXT", nullable: false, defaultValue: "");
        migrationBuilder.AddColumn<string>(name: "OwnerId", table: "Questions", type: "TEXT", nullable: true);
        migrationBuilder.Sql(@"
            UPDATE Questions SET
                Subject = (SELECT Name FROM Subjects WHERE Subjects.Id = Questions.SubjectId),
                OwnerId = (SELECT OwnerId FROM Subjects WHERE Subjects.Id = Questions.SubjectId);
        ");
        migrationBuilder.DropTable(name: "AdventureSubjects");
        migrationBuilder.DropTable(name: "Adventures");
        migrationBuilder.DropIndex(name: "IX_Questions_SubjectId", table: "Questions");
        migrationBuilder.DropColumn(name: "SubjectId", table: "Questions");
        migrationBuilder.DropTable(name: "Subjects");
    }
}
