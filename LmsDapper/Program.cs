
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;


            var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json")
                .Build();

        var connectionstring = configuration.GetConnectionString("DefaultConnection");
        using var connection = new SqlConnection(connectionstring);

        // D01
        const int pageSize = 10;

        string sql = """
    SELECT c.Code, c.Title, c.CreditHours, d.Name AS DepartmentName
    FROM academic.Courses AS c
    INNER JOIN academic.Departments AS d ON d.Id = c.DepartmentId
    WHERE (@DepartmentCode IS NULL OR d.Code = @DepartmentCode)
      AND (@TitlePattern IS NULL OR c.Title LIKE @TitlePattern)
      AND (@MinCreditHours IS NULL OR c.CreditHours >= @MinCreditHours)
    ORDER BY c.Title
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
    """;


        // Run 1: page 1 with filters
        var p1 = new DynamicParameters();
        p1.Add("DepartmentCode", "CS");
        p1.Add("TitlePattern", "%data%");
        p1.Add("MinCreditHours", 3m);
        p1.Add("Offset", 0);
        p1.Add("PageSize", pageSize);

        var page1 =   await connection.QueryAsync<CourseRow>(sql, p1);
        foreach (var row in page1)
            Console.WriteLine($"1 | {row.Code} | {row.Title} | {row.CreditHours} | {row.DepartmentName}");

        // Run 2: page 2 with no filters
        var p2 = new DynamicParameters();
        p2.Add("DepartmentCode", null);
        p2.Add("TitlePattern", null);
        p2.Add("MinCreditHours", null);
        p2.Add("Offset", pageSize);
        p2.Add("PageSize", pageSize);

        var page2 = await connection.QueryAsync<CourseRow>(sql, p2);
        foreach (var row in page2)
            Console.WriteLine($"2 | {row.Code} | {row.Title} | {row.CreditHours} | {row.DepartmentName}");

// D02
// SingleOrDefault is preferred over FirstOrDefault for an e-mail lookup because
// e-mail should be unique: if duplicate accounts somehow exist, SingleOrDefault
// fails loudly instead of silently picking the first arbitrary user row.


 string Sql2 = """
    SELECT TOP (2)
        Id,
        FirstName,
        Status
    FROM [identity].Users
    WHERE Email = @Email;
    """;


string[] testEmails = ["finance.office@northbridge.edu", "ghost@simulation.academy"];

foreach (string email in testEmails)
{
    var loginParams = new DynamicParameters();
    loginParams.Add("Email", email);

    LoginUser? user = null;
    try
    {
        user = await connection.QuerySingleOrDefaultAsync<LoginUser>(Sql2, loginParams);
    }
    catch (Exception ex)
    {
        Console.WriteLine("wrong e-mail or password");
        continue;
    }

    if (user is null)
        Console.WriteLine("wrong e-mail or password");
    else
        Console.WriteLine($"welcome {user.FirstName}");
}
record LoginUser(long Id, string FirstName, byte Status);
 record CourseRow(string Code, string Title, decimal CreditHours, string DepartmentName);

