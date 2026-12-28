
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.Diagnostics;


            var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json")
                .Build();

        var connectionstring = configuration.GetConnectionString("DefaultConnection");
        using var connection = new SqlConnection(connectionstring);

// B01
await LmsDapper.BulkRegistrarJob.RunAsync(connectionstring);

//        // D01
//        const int pageSize = 10;

//        string sql = """
//    SELECT c.Code, c.Title, c.CreditHours, d.Name AS DepartmentName
//    FROM academic.Courses AS c
//    INNER JOIN academic.Departments AS d ON d.Id = c.DepartmentId
//    WHERE (@DepartmentCode IS NULL OR d.Code = @DepartmentCode)
//      AND (@TitlePattern IS NULL OR c.Title LIKE @TitlePattern)
//      AND (@MinCreditHours IS NULL OR c.CreditHours >= @MinCreditHours)
//    ORDER BY c.Title
//    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
//    """;


//        // Run 1: page 1 with filters
//        var p1 = new DynamicParameters();
//        p1.Add("DepartmentCode", "CS");
//        p1.Add("TitlePattern", "%data%");
//        p1.Add("MinCreditHours", 3m);
//        p1.Add("Offset", 0);
//        p1.Add("PageSize", pageSize);

//        var page1 =   await connection.QueryAsync<CourseRow>(sql, p1);
//        foreach (var row in page1)
//            Console.WriteLine($"1 | {row.Code} | {row.Title} | {row.CreditHours} | {row.DepartmentName}");

//        // Run 2: page 2 with no filters
//        var p2 = new DynamicParameters();
//        p2.Add("DepartmentCode", null);
//        p2.Add("TitlePattern", null);
//        p2.Add("MinCreditHours", null);
//        p2.Add("Offset", pageSize);
//        p2.Add("PageSize", pageSize);

//        var page2 = await connection.QueryAsync<CourseRow>(sql, p2);
//        foreach (var row in page2)
//            Console.WriteLine($"2 | {row.Code} | {row.Title} | {row.CreditHours} | {row.DepartmentName}");

//// D02
//// SingleOrDefault is preferred over FirstOrDefault for an e-mail lookup because
//// e-mail should be unique: if duplicate accounts somehow exist, SingleOrDefault
//// fails loudly instead of silently picking the first arbitrary user row.


// string Sql2 = """
//    SELECT 
//        Id,
//        FirstName,
//        Status
//    FROM [identity].Users
//    WHERE Email = @Email;
//    """;


//string[] testEmails = ["finance.office@northbridge.edu", "ghost@simulation.academy"];

//foreach (string email in testEmails)
//{
//    var loginParams = new DynamicParameters();
//    loginParams.Add("Email", email);

//    LoginUser? user = null;
//    try
//    {
//        user = await connection.QuerySingleOrDefaultAsync<LoginUser>(Sql2, loginParams);
//    }
//    catch (InvalidOperationException)
//    {
//        Console.WriteLine("wrong e-mail or password");
//        continue;
//    }

//    if (user is null)
//        Console.WriteLine("wrong e-mail or password");
//    else
//        Console.WriteLine($"welcome {user.FirstName}");
//}


//// D03
//const string checkSql = """
//    SELECT TOP (1) Id
//    FROM academic.Courses
//    WHERE Code = @Code;
//    """;

//const string deptIdSql = """
//    SELECT TOP (1) Id
//    FROM academic.Departments
//    WHERE Code = @DeptCode;
//    """;

//const string insertSql = """
//    INSERT INTO academic.Courses (Code, Title, CreditHours, DepartmentId)
//    OUTPUT INSERTED.Id
//    VALUES (@Code, @Title, @CreditHours, @DepartmentId);
//    """;

//const string updateSql = """
//    UPDATE academic.Courses
//    SET Title = @Title,
//        CreditHours = @CreditHours
//    WHERE Id = @Id
//      AND (Title <> @Title OR CreditHours <> @CreditHours);
//    """;

//const string verifySql = """
//    SELECT Code, Title, CreditHours
//    FROM academic.Courses
//    WHERE Id = @Id;
//    """;

//for (int run = 1; run <= 2; run++)
//{
//    string label = run == 1 ? "first" : "second";


//    var checkParams = new DynamicParameters();
//    checkParams.Add("Code", "CS999");

//    int? courseId = await connection.QueryFirstOrDefaultAsync<int?>(checkSql, checkParams);

//    if (courseId is null)
//    {
//        var deptParams = new DynamicParameters();
//        deptParams.Add("DeptCode", "CS");
//        int departmentId = await connection.QuerySingleAsync<int>(deptIdSql, deptParams);

//        var insertParams = new DynamicParameters();
//        insertParams.Add("Code", "CS999");
//        insertParams.Add("Title", "Cloud Security");
//        insertParams.Add("CreditHours", 3m);
//        insertParams.Add("DepartmentId", departmentId);

//        courseId = await connection.ExecuteScalarAsync<int>(insertSql, insertParams);
//        Console.WriteLine($"{label} create created CS999, Id {courseId}");
//    }
//    else
//    {
//        Console.WriteLine($"{label} create CS999 already exists (Id {courseId})");
//    }

//    var updateParams = new DynamicParameters();
//    updateParams.Add("Id", courseId.Value);
//    updateParams.Add("Title", "Cloud Security Engineering");
//    updateParams.Add("CreditHours", 4m);

//    int updated = await connection.ExecuteAsync(updateSql, updateParams);
//    Console.WriteLine(updated == 0
//        ? $"{label} update 0 rows updated: already up to date"
//        : $"{label} update {updated} row updated");

//    var verifyParams = new DynamicParameters();
//    verifyParams.Add("Id", courseId.Value);

//    var course = await connection.QuerySingleAsync<CourseSummary>(verifySql, verifyParams);
//    Console.WriteLine($"{label} verify {course.Code} | {course.Title} | {course.CreditHours:0.##} h");
//}


//// D04
//const string dashboardSql = """
//    WITH CurrentTerm AS (
//        SELECT TOP (1) Id
//        FROM delivery.AcademicTerms
//        WHERE Status = @TermStatus
//        ORDER BY Id DESC
//    )
//    SELECT
//        (SELECT COUNT(*)
//         FROM [identity].Users
//         WHERE Status = @ActiveStatus) AS ActiveStudents,
//        (SELECT COUNT(*)
//         FROM delivery.Sections AS s
//         WHERE s.TermId = (SELECT Id FROM CurrentTerm)
//           AND s.Status = @OpenStatus) AS OpenSections,
//        (SELECT COUNT(*)
//         FROM finance.Invoices
//         WHERE Status <> @PaidStatus) AS UnpaidInvoices;
//    """;


//var dashboardParams = new DynamicParameters();
//dashboardParams.Add("TermStatus", (byte)1);
//dashboardParams.Add("ActiveStatus", (byte)1);
//dashboardParams.Add("OpenStatus", (byte)1);
//dashboardParams.Add("PaidStatus", (byte)2);

//var dashboard = await connection.QuerySingleAsync<Dashboard>(dashboardSql, dashboardParams);

//Console.WriteLine("Active Students\tOpen Sections\tUnpaid Invoices");
//Console.WriteLine($"{dashboard.ActiveStudents}\t\t{dashboard.OpenSections}\t\t{dashboard.UnpaidInvoices}");



// D05
// Diagnosis: N+1 query problem. For N sections in the current term, the old code
// executes 1 query for sections + N queries for Courses + N queries for Enrollments
// (1 + 2N round-trips). As the term grows, network latency, connection/reader
// overhead, and repeated index lookups cause execution time to scale linearly/worse.

const string currentTermSql = """
    SELECT TOP (1) Id
    FROM delivery.AcademicTerms
    WHERE Status = @Status
    ORDER BY Id DESC;
    """;

const string newSectionsSql = """
    SELECT
        s.SectionCode,
        c.Code AS CourseCode,
        c.Title AS CourseTitle,
        COUNT(e.Id) AS Students
    FROM delivery.Sections AS s
    INNER JOIN academic.Courses AS c
        ON c.Id = s.CourseId
    LEFT JOIN delivery.Enrollments AS e
        ON e.SectionId = s.Id
    WHERE s.TermId = @TermId
    GROUP BY
        s.Id,
        s.SectionCode,
        c.Code,
        c.Title
    ORDER BY
        s.SectionCode;
    """;


var termParams = new DynamicParameters();
termParams.Add("Status", (byte)1);
int currentTermId = await connection.QuerySingleAsync<int>(currentTermSql, termParams);

// Step 1: Old version (timed, kept in its original form)
var oldSw = Stopwatch.StartNew();

var sections = await connection.QueryAsync<Section>(
    "SELECT * FROM delivery.Sections WHERE TermId = @TermId",
    new { TermId = currentTermId });

var oldLines = new List<string>();
foreach (var section in sections)
{
    var course = await connection.QueryFirstAsync<Course>(
        "SELECT * FROM academic.Courses WHERE Id = @Id",
        new { Id = section.CourseId });
    var students = await connection.ExecuteScalarAsync<int>(
        "SELECT COUNT(*) FROM delivery.Enrollments WHERE SectionId = @Id",
        new { Id = section.Id });
    oldLines.Add($"{section.SectionCode} | {course.Code} | {course.Title} | {students}");
}

oldSw.Stop();
Console.WriteLine($"old ({oldLines.Count} rows) {string.Join(" || ", oldLines.Take(3))} ... took {oldSw.ElapsedMilliseconds} ms");
// Step 3 & 4: New version (timed)
var newSw = Stopwatch.StartNew();

var newParams = new DynamicParameters();
newParams.Add("TermId", currentTermId);
var rows = (await connection.QueryAsync<SectionSummaryRow>(newSectionsSql, newParams)).ToList();

newSw.Stop();

string formattedRows = string.Join(" || ",
    rows.Select(r => $"{r.SectionCode} | {r.CourseCode} | {r.CourseTitle} | {r.Students}"));

Console.WriteLine($"new ({rows.Count} rows) {string.Join(" || ", rows.Take(3).Select(r => $"{r.SectionCode} | {r.CourseCode} | {r.CourseTitle} | {r.Students}"))} ... took {newSw.ElapsedMilliseconds} ms");

// D06
// Dapper knows where Course columns start without splitOn because its default
// splitOn column is "Id". Placing c.Id right after the Section columns makes
// Dapper split the single SQL row at the second Id column automatically.

const string d06TermSql = """
    SELECT TOP (1) Id
    FROM delivery.AcademicTerms
    WHERE Status = @Status
    ORDER BY Id DESC;
    """;

const string d06SectionsSql = """
    SELECT
        s.Id,
        s.CourseId,
        s.TermId,
        s.SectionCode,
        s.Capacity,
        s.Location,
        s.CreatedAtUtc,
        s.RowVersion,
        s.DeliveryMode,
        s.Status,
        c.Id,
        c.DepartmentId,
        c.Code,
        c.Title,
        c.Description,
        c.CreditHours,
        c.PassingScore,
        c.IsActive,
        c.CreatedAtUtc,
        c.Price
    FROM delivery.Sections AS s
    INNER JOIN academic.Courses AS c
        ON c.Id = s.CourseId
    WHERE s.TermId = @TermId
    ORDER BY s.SectionCode;
    """;


var d06TermParams = new DynamicParameters();
d06TermParams.Add("Status", (byte)1);
int d06CurrentTermId = await connection.QuerySingleAsync<int>(d06TermSql, d06TermParams);

var d06Params = new DynamicParameters();
d06Params.Add("TermId", d06CurrentTermId);

var d06Sections = await connection.QueryAsync<SectionWithCourse, Course, SectionWithCourse>(
    d06SectionsSql,
    (section, course) =>
    {
        section.Course = course;
        return section;
    },
    d06Params);

Console.WriteLine("Section\tCourse Title");
foreach (var section in d06Sections)
{
    Console.WriteLine($"{section.SectionCode} | {section.Course.Title}");
}


// D07
// If splitOn is removed, Dapper defaults to splitting at "Id". Because neither
// the StudentProfile slice (starts at StudentNumber) nor the User slice (starts
// at FirstName) begins with an Id column, Dapper cannot find the split points,
// leaving Student/User objects null or unmapped (or failing materialization).
// Prefer the term covering @AsOfDate; if none exists in LmsTrainingLab, fall back to the newest active term (e.g., SUM-2027).

const string d07Sql = """
    WITH MatchedTerm AS (
        SELECT TOP (1) Id
        FROM  delivery.AcademicTerms
        WHERE Status = @TermStatus
          AND @AsOfDate BETWEEN StartDate AND EndDate
        ORDER BY StartDate DESC, Id DESC
    ),
    CurrentTerm AS (
        SELECT Id FROM MatchedTerm
        UNION ALL
        SELECT TOP (1) Id
        FROM delivery.AcademicTerms
        WHERE NOT EXISTS (SELECT 1 FROM MatchedTerm)
          AND Status = @TermStatus
        ORDER BY Id DESC
    )
    
    SELECT TOP (10)
        i.Id,
        i.InvoiceNumber,
        i.TotalAmount,
        i.PaidAmount,
        i.Status,
        sp.StudentNumber,
        u.FirstName,
        u.LastName,
        u.Email
    FROM finance.Invoices AS i
    INNER JOIN [identity].StudentProfiles AS sp
        ON sp.Id = i.StudentId
    INNER JOIN [identity].Users AS u
        ON u.Id = sp.UserId
    WHERE i.TermId = (SELECT Id FROM CurrentTerm)
      AND i.TotalAmount > i.PaidAmount
      AND i.Status <> @PaidStatus
    ORDER BY (i.TotalAmount - i.PaidAmount) DESC;
    """;


var d07Params = new DynamicParameters();
d07Params.Add("TermStatus", (byte)1);
d07Params.Add("PaidStatus", (byte)2);
d07Params.Add("AsOfDate", DateTime.UtcNow.Date);
var topInvoices = await connection.QueryAsync<InvoiceRow, StudentProfileRow, UserRow, InvoiceRow>(
    d07Sql,
    (invoice, student, user) =>
    {
        student.User = user;
        invoice.Student = student;
        return invoice;
    },
    d07Params,
    splitOn: "StudentNumber,FirstName");

Console.WriteLine("Invoice Number | Student Number | Student Name | Email | Remaining (EGP)");
foreach (var inv in topInvoices)
{
    decimal remaining = inv.TotalAmount - inv.PaidAmount;
    Console.WriteLine($"{inv.InvoiceNumber} | {inv.Student.StudentNumber} | {inv.Student.User.FirstName} {inv.Student.User.LastName} | {inv.Student.User.Email} | {remaining:N2}");
}

// D08
const string d08CreatedByUserSql = """
    SELECT TOP (1) Id
    FROM [identity].Users
    ORDER BY Id ASC;
    """;

const string d08OldestSql = """
    SELECT TOP (1) Id, InvoiceNumber, TotalAmount, PaidAmount, Status
    FROM finance.Invoices
    WHERE TotalAmount > PaidAmount
      AND Status <> @PaidStatus
    ORDER BY Id ASC;
    """;

const string d08InsertPaymentSql = """
    INSERT INTO finance.Payments (InvoiceId, PaymentMethodId, Amount, PaidAtUtc, CreatedByUserId)
    OUTPUT INSERTED.Id
    VALUES (@InvoiceId, @PaymentMethodId, @Amount, SYSUTCDATETIME(), @CreatedByUserId);
    """;

const string d08UpdateInvoiceSql = """
    UPDATE finance.Invoices
    SET PaidAmount = PaidAmount + @Amount
    WHERE Id = @Id
      AND (TotalAmount - PaidAmount) >= @Amount;
    """;

const string d08MarkPaidSql = """
    UPDATE finance.Invoices
    SET Status = @PaidStatus
    WHERE Id = @Id
      AND TotalAmount = PaidAmount;
    """;

const string d08CountPaymentsSql = """
    SELECT COUNT(*)
    FROM finance.Payments
    WHERE InvoiceId = @InvoiceId;
    """;

await connection.OpenAsync();

long createdByUserId = await connection.ExecuteScalarAsync<long>(d08CreatedByUserSql);

var d08FindParams = new DynamicParameters();
d08FindParams.Add("PaidStatus", (byte)2);
var targetInvoice = await connection.QuerySingleAsync<TargetInvoice>(d08OldestSql, d08FindParams);

decimal initialRemaining = targetInvoice.TotalAmount - targetInvoice.PaidAmount;
decimal[] tries = [500m, initialRemaining + 1000m, 0m, initialRemaining - 500m];
string[] tryLabels = ["pay 500", "pay too much", "pay 0", "pay the rest"];

for (int i = 0; i < tries.Length; i++)
{
    decimal amount = tries[i];
    string label = tryLabels[i];

    if (amount <= 0)
    {
        Console.WriteLine($"{label}: rejected: amount must be more than 0");
        continue;
    }

    using var tx = connection.BeginTransaction();

    var payParams = new DynamicParameters();
    payParams.Add("InvoiceId", targetInvoice.Id);
    payParams.Add("PaymentMethodId", (byte)1);
    payParams.Add("Amount", amount);
    payParams.Add("CreatedByUserId", createdByUserId);
    long paymentId = await connection.ExecuteScalarAsync<long>(d08InsertPaymentSql, payParams, transaction: tx);

    var updParams = new DynamicParameters();
    updParams.Add("Id", targetInvoice.Id);
    updParams.Add("Amount", amount);
    int updatedRows = await connection.ExecuteAsync(d08UpdateInvoiceSql, updParams, transaction: tx);

    if (updatedRows == 0)
    {
        tx.Rollback();
        var countParams = new DynamicParameters();
        countParams.Add("InvoiceId", targetInvoice.Id);
        int paymentsCount = await connection.ExecuteScalarAsync<int>(d08CountPaymentsSql, countParams, transaction: tx);
        Console.WriteLine($"{label}: rolled back: payment is more than the remaining amount (payments still {paymentsCount})");
        continue;
    }

    var markParams = new DynamicParameters();
    markParams.Add("Id", targetInvoice.Id);
    markParams.Add("PaidStatus", (byte)2);
    int markedPaid = await connection.ExecuteAsync(d08MarkPaidSql, markParams, transaction: tx);

    tx.Commit();

    decimal remaining = targetInvoice.TotalAmount - targetInvoice.PaidAmount - amount;
    targetInvoice = targetInvoice with { PaidAmount = targetInvoice.PaidAmount + amount };

    Console.WriteLine(markedPaid > 0 || remaining <= 0
        ? $"{label}: payment {paymentId} recorded, invoice {targetInvoice.InvoiceNumber} is fully paid"
        : $"{label}: payment {paymentId} recorded, remaining {remaining:N2} EGP");
}
// D09
const string d09Sql = """
    WITH StatusIds AS
    (
        SELECT
            MAX(CASE WHEN Code = 'ENROLLED'  THEN Id END) AS EnrolledId,
            MAX(CASE WHEN Code = 'COMPLETED' THEN Id END) AS CompletedId,
            MAX(CASE WHEN Code = 'FAILED'    THEN Id END) AS FailedId
        FROM ref.EnrollmentStatuses
    )
    SELECT
        t.TermCode AS TermCode,
        SUM(CASE WHEN e.EnrollmentStatusId = s.EnrolledId  THEN 1 ELSE 0 END) AS Enrolled,
        SUM(CASE WHEN e.EnrollmentStatusId = s.CompletedId THEN 1 ELSE 0 END) AS Completed,
        SUM(CASE WHEN e.EnrollmentStatusId = s.FailedId    THEN 1 ELSE 0 END) AS Failed,
        CAST(AVG(CAST(e.FinalScore AS decimal(10, 2))) AS decimal(10, 2)) AS AverageScore
    FROM delivery.Enrollments AS e
    INNER JOIN delivery.Sections AS sec
        ON sec.Id = e.SectionId
    INNER JOIN academic.Courses AS c
        ON c.Id = sec.CourseId
    INNER JOIN delivery.AcademicTerms AS t
        ON t.Id = sec.TermId
    CROSS JOIN StatusIds AS s
    WHERE c.Code = @CourseCode
    GROUP BY t.Id, t.TermCode, s.EnrolledId, s.CompletedId, s.FailedId
    HAVING COUNT(e.Id) >= @MinEnrollments
    ORDER BY t.Id ASC;
    """;

var d09Params = new DynamicParameters();
d09Params.Add("CourseCode", "CS101");
d09Params.Add("MinEnrollments", 20);

var termStats = await connection.QueryAsync<TermStats>(d09Sql, d09Params);

foreach (var row in termStats)
{
    Console.WriteLine($"{row.TermCode} | {row.Enrolled} | {row.Completed} | {row.Failed} | {row.AverageScore:N2}");
}


// D10
string[] codesToRetire = ["CS999", "OLD101", "OLD102"];

const string d10Sql = """
    UPDATE academic.Courses
    SET IsActive = @Inactive
    WHERE Code IN @Codes
      AND IsActive = @Active;
    """;

for (int run = 1; run <= 2; run++)
{
    string label = run == 1 ? "first" : "second";

    var d10Params = new DynamicParameters();
    d10Params.Add("Codes", codesToRetire);
    d10Params.Add("Inactive", false);
    d10Params.Add("Active", true);

    int retired = await connection.ExecuteAsync(d10Sql, d10Params);
    Console.WriteLine($"{label} {retired} {(retired == 1 ? "course" : "courses")} retired");
}



record LoginUser(long Id, string FirstName, byte Status);
 record CourseRow(string Code, string Title, decimal CreditHours, string DepartmentName);
record CourseSummary(string Code, string Title, decimal CreditHours);
record Dashboard(int ActiveStudents, int OpenSections, int UnpaidInvoices);
record Section(
    long Id,
    int CourseId,
    int TermId,
    string SectionCode,
    short Capacity,
    string? Location,
    DateTime CreatedAtUtc,
    byte[]? RowVersion,
    byte DeliveryMode,
    byte Status);
record Course(
    int Id,
    int DepartmentId,
    string Code,
    string Title,
    string? Description,
    decimal CreditHours,
    decimal PassingScore,
    bool IsActive,
    DateTime CreatedAtUtc,
    decimal Price);
record SectionSummaryRow(string SectionCode, string CourseCode, string CourseTitle, int Students);
class SectionWithCourse
{
    public long Id { get; set; }
    public int CourseId { get; set; }
    public int TermId { get; set; }
    public string SectionCode { get; set; } = "";
    public short Capacity { get; set; }
    public string? Location { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public byte[]? RowVersion { get; set; }
    public byte DeliveryMode { get; set; }
    public byte Status { get; set; }
    public Course Course { get; set; } = null!;
}

class InvoiceRow
{
    public long Id { get; set; }
    public string InvoiceNumber { get; set; } = "";
    public decimal TotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public byte Status { get; set; }
    public StudentProfileRow Student { get; set; } = null!;
}

class StudentProfileRow
{
    public string StudentNumber { get; set; } = "";
    public UserRow User { get; set; } = null!;
}

class UserRow
{
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string Email { get; set; } = "";
}

record TargetInvoice(long Id, string InvoiceNumber, decimal TotalAmount, decimal PaidAmount, byte Status);
record TermStats(string TermCode, int Enrolled, int Completed, int Failed, decimal? AverageScore);
