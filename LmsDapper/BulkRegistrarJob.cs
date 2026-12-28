using System.Globalization;
using ClosedXML.Excel;
using Dapper;
using Microsoft.Data.SqlClient;
using RepoDb;

namespace LmsDapper;

internal static class BulkRegistrarJob
{
    private static bool _repoDbInitialized;

    public static async Task RunAsync(string connectionString)
    {
        if (!_repoDbInitialized)
        {
            GlobalConfiguration.Setup().UseSqlServer();
            _repoDbInitialized = true;
        }

        var excelPath = ResolveExcelPath();

        using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();

        // Step 3: Load existing students using a clear class (no tuple issues)
        var existingRows = await connection.QueryAsync<ExistingStudentRow>(
            new CommandDefinition(
                "SELECT StudentNumber, CurrentGpa FROM [identity].StudentProfiles;",
                commandTimeout: 300));

        var existingStudents = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var currentGpaByStudent = new Dictionary<string, decimal?>(StringComparer.OrdinalIgnoreCase);

        foreach (var row in existingRows)
        {
            var trimmed = row.StudentNumber?.Trim();
            if (string.IsNullOrEmpty(trimmed)) continue;

            existingStudents.Add(trimmed);
            currentGpaByStudent[trimmed] = row.CurrentGpa;
        }

        int rowsInFile = 0;
        int unknownStudentCount = 0;
        int invalidGpaCount = 0;
        int duplicatesRemoved = 0;

        var latestByStudent = new Dictionary<string, StudentProfileBulkUpdate>(StringComparer.OrdinalIgnoreCase);

        // Step 1: Read sheet "Students" with ClosedXML
        using (var workbook = new XLWorkbook(excelPath))
        {
            var worksheet = workbook.Worksheet("Students");
            var lastRow = worksheet.LastRowUsed()?.RowNumber() ?? 1;

            // Find column indexes by header name instead of guessing 1, 2, 3
            var headerRow = worksheet.Row(1);
            int lastCol = headerRow.LastCellUsed()?.Address.ColumnNumber ?? 3;
            int colStudentNumber = 1, colGpa = 2, colPhone = 3;

            for (int c = 1; c <= lastCol; c++)
            {
                var header = headerRow.Cell(c).GetString().Trim();
                if (header.Equals("StudentNumber", StringComparison.OrdinalIgnoreCase)) colStudentNumber = c;
                else if (header.Equals("CurrentGpa", StringComparison.OrdinalIgnoreCase)) colGpa = c;
                else if (header.Equals("EmergencyContactPhone", StringComparison.OrdinalIgnoreCase)) colPhone = c;
            }

            for (int rowNum = 2; rowNum <= lastRow; rowNum++)
            {
                var row = worksheet.Row(rowNum);

                // Step 2: Trim StudentNumber
                var studentNumber = row.Cell(colStudentNumber).GetString().Trim();
                var gpaText = row.Cell(colGpa).GetString().Trim();
                var phoneRaw = row.Cell(colPhone).GetString().Trim();

                if (string.IsNullOrEmpty(studentNumber) && string.IsNullOrEmpty(gpaText) && string.IsNullOrEmpty(phoneRaw))
                    continue;

                rowsInFile++;

                // Step 3: Unknown student number rejects the row
                if (!existingStudents.Contains(studentNumber))
                {
                    unknownStudentCount++;
                    Console.WriteLine($"Row {rowNum}: rejected - unknown student number '{studentNumber}'");
                    continue;
                }

                // Step 2 & 4: Empty GPA keeps current GPA; otherwise must be 0 to 4
                decimal? finalGpa;
                if (string.IsNullOrEmpty(gpaText))
                {
                    finalGpa = currentGpaByStudent[studentNumber];
                }
                else if (!decimal.TryParse(gpaText, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsedGpa)
                         || parsedGpa < 0m || parsedGpa > 4m)
                {
                    invalidGpaCount++;
                    Console.WriteLine($"Row {rowNum}: rejected - invalid GPA '{gpaText}'");
                    continue;
                }
                else
                {
                    finalGpa = parsedGpa;
                }

                // Step 4: Empty phone saves NULL
                string? emergencyPhone = string.IsNullOrEmpty(phoneRaw) ? null : phoneRaw;

                // Step 5: Duplicates - last valid row wins
                if (latestByStudent.ContainsKey(studentNumber))
                    duplicatesRemoved++;

                latestByStudent[studentNumber] = new StudentProfileBulkUpdate
                {
                    StudentNumber = studentNumber,
                    CurrentGpa = finalGpa,
                    EmergencyContactPhone = emergencyPhone
                };
            }
        }

        var toUpdate = latestByStudent.Values.ToList();

        // Step 6: One bulk update inside one transaction
        using var transaction = connection.BeginTransaction();
        int updatedInDb;

        try
        {
            updatedInDb = await connection.BulkUpdateAsync(
                tableName: "identity.StudentProfiles",
                entities: toUpdate,
                qualifiers: entity => entity.StudentNumber,
                transaction: transaction);

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }

        // Step 7: Report
        int totalRejected = unknownStudentCount + invalidGpaCount;
        Console.WriteLine($"Rows in file        : {rowsInFile:N0}");
        Console.WriteLine($"Rejected            : {totalRejected:N0} ({unknownStudentCount} unknown student number, {invalidGpaCount} invalid GPA)");
        Console.WriteLine($"Duplicates removed  : {duplicatesRemoved:N0}");
        Console.WriteLine($"Sent to database    : {toUpdate.Count:N0}");
        Console.WriteLine($"Updated in database : {updatedInDb:N0}");
    }

    private static string ResolveExcelPath()
    {
        var candidates = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "LmsLinq", "student-updates.xlsx"),
            Path.Combine(Directory.GetCurrentDirectory(), "..", "LmsLinq", "student-updates.xlsx"),
            Path.Combine(Directory.GetCurrentDirectory(), "LmsLinq", "student-updates.xlsx"),
            @"C:\Users\mahmoud\source\repos\Safty952003-LINQ2-and-dapper\LmsLinq\student-updates.xlsx"
        };

        foreach (var candidate in candidates)
        {
            var fullPath = Path.GetFullPath(candidate);
            if (File.Exists(fullPath))
                return fullPath;
        }

        throw new FileNotFoundException("Could not find LmsLinq\\student-updates.xlsx.");
    }

    private sealed class ExistingStudentRow
    {
        public string? StudentNumber { get; set; }
        public decimal? CurrentGpa { get; set; }
    }

    private sealed class StudentProfileBulkUpdate
    {
        public string StudentNumber { get; set; } = string.Empty;
        public decimal? CurrentGpa { get; set; }
        public string? EmergencyContactPhone { get; set; }
    }
}
