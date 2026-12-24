using LmsLinq;
using LmsLinq.Data;
using LmsLinq.Models;

// Pure C# (.NET 10) in-memory LMS — practice LINQ against real-shaped data.
var db = LmsDb.CreateSeeded(seed: 42);


// gpa > 2


// selectMany => allow projection
// source => studentProfile
// target => ernrollments

var names = db.DepartmentList
    .Where(d => d.Code == "CS")
    .SelectMany(d => d.Courses)
    .SelectMany(c => c.Sections)
    .Where(s => s.Term.TermCode == "2026-SPRING")
    .SelectMany(s => s.Instructors)
    .Select(t => t.Instructor.User.FirstName)
    .Distinct();

// Q01
var q01 = db.CourseList
    .Where(course => course.IsActive
        && course.CreditHours >= 3
        && course.Department.Code == "AI"
        && course.Modules.Any(courseModule => courseModule.IsPublished))
    .Select(course => new
    {
        CourseCode = course.Code,
        CourseTitle = course.Title,
        CreditHours = course.CreditHours,
        PublishedModules = course.Modules.Count(courseModule => courseModule.IsPublished)
    })
    .OrderByDescending(row => row.CreditHours)
    .ThenBy(row => row.CourseTitle);
Console.WriteLine("Q01 Results:");
foreach (var row in q01)
    Console.WriteLine($"{row.CourseCode} | {row.CourseTitle} | {row.CreditHours} | {row.PublishedModules}");

// Q02
var q02 = db.SectionList
    .Where(section => section.Term.TermCode == "2026-SPRING" && section.Course.Department.Code == "CS")
    .SelectMany(
        section => section.Instructors,
        (section, assignment) => new { Section = section, Assignment = assignment })
    .GroupBy(item => item.Assignment.Instructor)
    .Select(group => new
    {
        InstructorName = $"{group.Key.User.FirstName} {group.Key.User.LastName}",
        AcademicTitle = group.Key.AcademicTitle ?? "",
        SectionsCount = group.Select(item => item.Section.Id).Distinct().Count(),
        DifferentCoursesCount = group.Select(item => item.Section.CourseId).Distinct().Count()
    })
    .OrderByDescending(row => row.SectionsCount)
    .ThenByDescending(row => row.DifferentCoursesCount)
    .ThenBy(row => row.InstructorName);
Console.WriteLine("Q02 Results:");
foreach (var row in q02)
    Console.WriteLine($"{row.InstructorName} | {row.AcademicTitle} | {row.SectionsCount} | {row.DifferentCoursesCount}");