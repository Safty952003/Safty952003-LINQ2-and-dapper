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

// Q03
var q03 = db.EnrollmentList
    .Where(enrollment => enrollment.FinalScore.HasValue)
    .GroupBy(enrollment => new
    {
        TermCode = enrollment.Section.Term.TermCode,
        DepartmentCode = enrollment.Section.Course.Department.Code
    })
    .Where(group => group.Count() >= 50)
    .Select(group => new
    {
        group.Key.TermCode,
        group.Key.DepartmentCode,
        GradedCount = group.Count(),
        AverageScore = group.Average(enrollment => enrollment.FinalScore!.Value)
    })
    .OrderBy(row => row.TermCode)
    .ThenByDescending(row => row.AverageScore);
Console.WriteLine("Q03 Results:");
foreach (var row in q03)
    Console.WriteLine($"{row.TermCode} | {row.DepartmentCode} | {row.GradedCount} | {row.AverageScore:F2}");

// Q04
var q04 = db.InvoiceList
    .Where(invoice => invoice.TotalAmount > invoice.PaidAmount)
    .AggregateBy(
        invoice => invoice.StudentId,
        seed: (InvoiceCount: 0, OwedAmount: 0m),
        (state, invoice) => (
            InvoiceCount: state.InvoiceCount + 1,
            OwedAmount: state.OwedAmount + (invoice.TotalAmount - invoice.PaidAmount)))
    .Where(entry => entry.Value.OwedAmount > 15_000m)
    .Join(
        db.StudentList,
        entry => entry.Key,
        student => student.Id,
        (entry, student) => new
        {
            student.StudentNumber,
            StudentName = $"{student.User.FirstName} {student.User.LastName}",
            Invoices = entry.Value.InvoiceCount,
            Owed = entry.Value.OwedAmount
        })
    .OrderByDescending(row => row.Owed);
Console.WriteLine("Q04 Results:");
foreach (var row in q04)
    Console.WriteLine($"{row.StudentNumber} | {row.StudentName} | {row.Invoices} | {row.Owed:N0}");

// Q05
var q05 = db.AcademicTermList
    .LeftJoin(
        db.InvoiceList,
        term => term.Id,
        invoice => invoice.TermId,
        (term, invoice) => new { Term = term, Invoice = invoice })
    .GroupBy(item => item.Term)
    .Select(group => new
    {
        group.Key.TermCode,
        InvoicesCount = group.Count(item => item.Invoice is not null),
        BilledAmount = group.Sum(item => item.Invoice?.TotalAmount ?? 0m),
        CollectedAmount = group.Sum(item => item.Invoice?.PaidAmount ?? 0m)
    })
    .OrderBy(row => row.TermCode);
Console.WriteLine("Q05 Results:");
foreach (var row in q05)
    Console.WriteLine($"{row.TermCode} | {row.InvoicesCount} | {row.BilledAmount:N0} | {row.CollectedAmount:N0}");

// Q06
var completedCourseIdsByStudent = db.EnrollmentList
    .Where(enrollment => enrollment.FinalScore.HasValue
        && enrollment.FinalScore.Value >= enrollment.Section.Course.PassingScore)
    .ToLookup(enrollment => enrollment.StudentId, enrollment => enrollment.Section.CourseId);

var q06 = db.EnrollmentList
    .Where(enrollment => enrollment.FinalScore.HasValue
        && enrollment.FinalScore.Value < enrollment.Section.Course.PassingScore)
    .SelectMany(
        failedEnrollment => db.EnrollmentList.Where(passedEnrollment =>
            passedEnrollment.StudentId == failedEnrollment.StudentId
            && passedEnrollment.Section.CourseId == failedEnrollment.Section.CourseId
            && passedEnrollment.FinalScore.HasValue
            && passedEnrollment.FinalScore.Value >= passedEnrollment.Section.Course.PassingScore
            && string.Compare(
                passedEnrollment.Section.Term.TermCode,
                failedEnrollment.Section.Term.TermCode,
                StringComparison.Ordinal) > 0),
        (failedEnrollment, passedEnrollment) => new
        {
            StudentNumber = failedEnrollment.Student.StudentNumber,
            CourseCode = failedEnrollment.Section.Course.Code,
            FailedIn = failedEnrollment.Section.Term.TermCode,
            PassedIn = passedEnrollment.Section.Term.TermCode,
            PassingScore = passedEnrollment.FinalScore!.Value
        })
    .Distinct()
    .OrderBy(row => row.StudentNumber)
    .ThenBy(row => row.CourseCode)
    .ThenBy(row => row.FailedIn);
Console.WriteLine("Q06 Results:");
foreach (var row in q06)
    Console.WriteLine($"{row.StudentNumber} | {row.CourseCode} | {row.FailedIn} | {row.PassedIn} | {row.PassingScore:F2}");

// Q07
var targetStudent = db.StudentList.First(student => student.StudentNumber == "S202000001");

var activeProgramId = db.ProgramMembershipList
    .Where(membership => membership.StudentId == targetStudent.Id && membership.IsActive && !membership.IsDeleted)
    .Select(membership => membership.ProgramId)
    .First();

var requiredProgramCourses = db.ProgramCourseList
    .Where(programCourse => programCourse.ProgramId == activeProgramId && programCourse.IsRequired);

var passedCourseIds = db.EnrollmentList
    .Where(enrollment => enrollment.StudentId == targetStudent.Id
        && enrollment.FinalScore.HasValue
        && enrollment.FinalScore.Value >= enrollment.Section.Course.PassingScore)
    .Select(enrollment => enrollment.Section.CourseId);

var q07 = requiredProgramCourses
    .ExceptBy(passedCourseIds, programCourse => programCourse.CourseId)
    .OrderBy(programCourse => programCourse.RecommendedTerm ?? byte.MaxValue)
    .ThenBy(programCourse => programCourse.Course.Code)
    .Select(programCourse => new
    {
        RecommendedTerm = programCourse.RecommendedTerm,
        CourseCode = programCourse.Course.Code,
        CourseTitle = programCourse.Course.Title
    });
Console.WriteLine("Q07 Results:");
foreach (var row in q07)
    Console.WriteLine($"{row.RecommendedTerm} | {row.CourseCode} | {row.CourseTitle}");

// Q08
var busiestSection = db.SectionList
    .Where(section => section.Term.TermCode == "2026-SPRING")
    .MaxBy(section => section.Enrollments.Count(enrollment => enrollment.EnrollmentStatus.CountsTowardCapacity))!;

var instructorContacts = busiestSection.Instructors
    .Select(assignment => new
    {
        Section = busiestSection.SectionCode,
        Role = "Instructor",
        Email = assignment.Instructor.User.Email
    });

var studentContacts = busiestSection.Enrollments
    .Where(enrollment => enrollment.EnrollmentStatus.CountsTowardCapacity)
    .Select(enrollment => new
    {
        Section = busiestSection.SectionCode,
        Role = "Student",
        Email = enrollment.Student.User.Email
    });

var q08 = instructorContacts.UnionBy(studentContacts, contact => contact.Email);
Console.WriteLine("Q08 Results:");
foreach (var row in q08)
    Console.WriteLine($"{row.Section} | {row.Role} | {row.Email}");

// Q09
var passedLookup = db.EnrollmentList
    .Where(enrollment => enrollment.FinalScore.HasValue)
    .ToLookup(
        enrollment => (StudentId: enrollment.StudentId, CourseId: enrollment.Section.CourseId),
        enrollment => enrollment.FinalScore!.Value);

var springCsEnrollments = db.EnrollmentList
    .Where(enrollment => enrollment.Section.Term.TermCode == "2026-SPRING"
        && enrollment.Section.Course.Department.Code == "CS");

var q09 = springCsEnrollments
    .SelectMany(
        enrollment => db.CoursePrerequisiteList.Where(prereq => prereq.CourseId == enrollment.Section.CourseId),
        (enrollment, prereq) => new
        {
            StudentNumber = enrollment.Student.StudentNumber,
            StudentId = enrollment.StudentId,
            EnrolledCourseCode = enrollment.Section.Course.Code,
            PrerequisiteCourseId = prereq.PrerequisiteCourseId,
            PrerequisiteCode = prereq.PrerequisiteCourse.Code,
            MinimumGrade = prereq.MinimumGradePercent
        })
    .Where(item =>
    {
        var scores = passedLookup[(item.StudentId, item.PrerequisiteCourseId)];
        return !scores.Any(score => score >= item.MinimumGrade);
    })
    .Select(item => new
    {
        item.StudentNumber,
        item.EnrolledCourseCode,
        item.PrerequisiteCode,
        item.MinimumGrade
    })
    .Distinct()
    .OrderBy(row => row.StudentNumber)
    .ThenBy(row => row.EnrolledCourseCode)
    .ThenBy(row => row.PrerequisiteCode);
Console.WriteLine("Q09 Results:");
foreach (var row in q09)
    Console.WriteLine($"{row.StudentNumber} | {row.EnrolledCourseCode} | {row.PrerequisiteCode} | {row.MinimumGrade}");

// Q10
var sectionsById = db.SectionList
    .Where(section => section.Term.TermCode == "2026-SPRING")
    .ToDictionary(section => section.Id);

var capacityCountsBySection = db.EnrollmentList
    .Where(enrollment => sectionsById.ContainsKey(enrollment.SectionId)
        && enrollment.EnrollmentStatus.CountsTowardCapacity)
    .GroupBy(enrollment => enrollment.SectionId)
    .ToDictionary(group => group.Key, group => group.Count());

var q10 = sectionsById.Values
    .Select(section => new
    {
        SectionCode = section.SectionCode,
        CourseCode = section.Course.Code,
        Capacity = (int)section.Capacity,
        Enrolled = capacityCountsBySection.GetValueOrDefault(section.Id, 0)
    })
    .Where(row => row.Enrolled > row.Capacity)
    .Select(row => new
    {
        row.SectionCode,
        row.CourseCode,
        row.Capacity,
        row.Enrolled,
        OverBy = row.Enrolled - row.Capacity
    })
    .OrderByDescending(row => row.OverBy)
    .ThenBy(row => row.SectionCode);
Console.WriteLine("Q10 Results:");
foreach (var row in q10)
    Console.WriteLine($"{row.SectionCode} | {row.CourseCode} | {row.Capacity} | {row.Enrolled} | {row.OverBy}");
// Q11
var cs2025Grades = db.EnrollmentList
    .Where(enrollment => enrollment.Section.Term.TermCode == "2025-SPRING"
        && enrollment.Section.Course.Department.Code == "CS"
        && !string.IsNullOrWhiteSpace(enrollment.FinalGrade))
    .Select(enrollment => enrollment.FinalGrade!)
    .CountBy(grade => grade)
    .ToList();

var totalGradedStudents = cs2025Grades.Sum(entry => entry.Value);

var q11 = cs2025Grades
    .Select(entry => new
    {
        Grade = entry.Key,
        Students = entry.Value,
        Percent = totalGradedStudents == 0 ? 0m : (decimal)entry.Value * 100m / totalGradedStudents
    })
    .OrderByDescending(row => row.Students)
    .ThenBy(row => row.Grade);
Console.WriteLine("Q11 Results:");
foreach (var row in q11)
    Console.WriteLine($"{row.Grade} | {row.Students} | {row.Percent:F1}%");

// Q12
var q12 = db.ProgramList
    .Where(program => program.IsActive && !program.IsDeleted)
    .OrderBy(program => program.Code)
    .Select(program => new
    {
        ProgramCode = program.Code,
        StudyPath = program.ProgramCourses
            .Where(programCourse => programCourse.IsRequired)
            .OrderBy(programCourse => programCourse.RecommendedTerm ?? byte.MaxValue)
            .ThenBy(programCourse => programCourse.Course.Code)
            .Take(5)
            .Select(programCourse => programCourse.Course.Code)
            .Aggregate(
                seed: "",
                func: (currentPath, courseCode) => string.IsNullOrEmpty(currentPath)
                    ? courseCode
                    : $"{currentPath} -> {courseCode}")
    });
Console.WriteLine("Q12 Results:");
foreach (var row in q12)
    Console.WriteLine($"{row.ProgramCode} | {row.StudyPath}");

// Q13
var q13 = db.SectionList
    .Where(section => section.Term.TermCode == "2026-SPRING"
        && section.Course.Department.Code == "CS")
    .GroupBy(section => section.Course)
    .Where(group => group.Count() > 1)
    .Select(group =>
    {
        var busiestSection = group.MaxBy(section => section.Enrollments.Count)!;
        var quietestSection = group.MinBy(section => section.Enrollments.Count)!;

        return new
        {
            CourseCode = group.Key.Code,
            BusiestSection = busiestSection.SectionCode,
            BusiestStudents = busiestSection.Enrollments.Count,
            QuietestSection = quietestSection.SectionCode,
            QuietestStudents = quietestSection.Enrollments.Count
        };
    })
    .OrderBy(row => row.CourseCode);
Console.WriteLine("Q13 Results:");
foreach (var row in q13)
    Console.WriteLine($"{row.CourseCode} | {row.BusiestSection} | {row.BusiestStudents} | {row.QuietestSection} | {row.QuietestStudents}");

// Q14
var cs101Seating = db.EnrollmentList
    .Where(enrollment => enrollment.Section.Term.TermCode == "2026-SPRING"
        && enrollment.Section.Course.Code == "CS101"
        && enrollment.EnrollmentStatus.Code == "ENROLLED")
    .OrderBy(enrollment => enrollment.Student.User.LastName)
    .ThenBy(enrollment => enrollment.Student.User.FirstName)
    .ThenBy(enrollment => enrollment.Student.StudentNumber)
    .Select(enrollment => enrollment.Student.StudentNumber)
    .Chunk(40)
    .Select((hallStudents, hallIndex) => new
    {
        Hall = $"Hall {hallIndex + 1}",
        SeatsUsed = hallStudents.Length,
        FirstStudent = hallStudents.First(),
        LastStudent = hallStudents.Last()
    });
Console.WriteLine("Q14 Results:");
foreach (var row in cs101Seating)
    Console.WriteLine($"{row.Hall} | {row.SeatsUsed} | {row.FirstStudent} | {row.LastStudent}");

// Q15
var rankedStudents = db.StudentList
    .Where(student => student.CurrentGpa.HasValue)
    .OrderByDescending(student => student.CurrentGpa!.Value)
    .ThenBy(student => student.StudentNumber)
    .Index()
    .Select(entry => new
    {
        Rank = entry.Index + 1,
        StudentNumber = entry.Item.StudentNumber,
        StudentName = $"{entry.Item.User.FirstName} {entry.Item.User.LastName}",
        Gpa = entry.Item.CurrentGpa!.Value
    })
    .ToList();

var page3 = rankedStudents
    .Skip(20)
    .Take(10);
Console.WriteLine("Q15 Results");
foreach (var row in page3)
    Console.WriteLine($"{row.Rank} | {row.StudentNumber} | {row.StudentName} | {row.Gpa:F2}");

var rank100Student = rankedStudents.ElementAtOrDefault(99);
if (rank100Student is not null)
    Console.WriteLine($"{rank100Student.Rank} | {rank100Student.StudentNumber} | {rank100Student.StudentName} | {rank100Student.Gpa:F2}");

// Q16
var mostGradedCourse = db.EnrollmentList
    .Where(enrollment => enrollment.FinalScore.HasValue)
    .GroupBy(enrollment => enrollment.Section.Course)
    .MaxBy(group => group.Count())!
    .Key;

var termAverages = db.EnrollmentList
    .Where(enrollment => enrollment.Section.CourseId == mostGradedCourse.Id
        && enrollment.FinalScore.HasValue)
    .GroupBy(enrollment => enrollment.Section.Term)
    .OrderBy(group => group.Key.StartDate)
    .Select(group => new
    {
        TermCode = group.Key.TermCode,
        AverageScore = group.Average(enrollment => enrollment.FinalScore!.Value)
    })
    .ToList();

var lastFourTerms = termAverages.TakeLast(4).ToList();
var previousTerms = lastFourTerms.SkipLast(1).ToList();
var currentTerms = lastFourTerms.Skip(1).ToList();

var q16 = currentTerms.Zip(
    previousTerms,
    (currentTerm, previousTerm) => new
    {
        CourseCode = mostGradedCourse.Code,
        Term = currentTerm.TermCode,
        AverageScore = currentTerm.AverageScore,
        Change = currentTerm.AverageScore - previousTerm.AverageScore
    });
Console.WriteLine("Q16 Results:");
foreach (var row in q16)
    Console.WriteLine($"{row.CourseCode} | {row.Term} | {row.AverageScore:F2} | {row.Change:+0.00;-0.00;0.00}");

// Q17
var walletPayerStudentIds = db.PaymentList
    .Where(payment => payment.PaymentMethod.Name.Contains("Wallet", StringComparison.OrdinalIgnoreCase)
        || payment.PaymentMethod.Code.Contains("WALLET", StringComparison.OrdinalIgnoreCase))
    .Select(payment => payment.Invoice.StudentId)
    .ToHashSet();

var q17 = db.InvoiceList
    .Where(invoice => walletPayerStudentIds.Contains(invoice.StudentId)
        && invoice.TotalAmount > invoice.PaidAmount)
    .GroupBy(invoice => invoice.Student)
    .Select(group => new
    {
        StudentNumber = group.Key.StudentNumber,
        StudentName = $"{group.Key.User.FirstName} {group.Key.User.LastName}",
        OpenInvoices = group.Count(),
        RemainingAmount = group.Sum(invoice => invoice.TotalAmount - invoice.PaidAmount)
    })
    .OrderByDescending(row => row.RemainingAmount)
    .ThenBy(row => row.StudentNumber);
Console.WriteLine("Q17 Results:");
foreach (var row in q17)
    Console.WriteLine($"{row.StudentNumber} | {row.StudentName} | {row.OpenInvoices} | {row.RemainingAmount:N0}");

// Q18
var q18 = db.EnrollmentList
    .OrderByDescending(enrollment => enrollment.EnrolledAtUtc)
    .DistinctBy(enrollment => enrollment.StudentId)
    .Where(enrollment => enrollment.EnrollmentStatus.Name.Equals("Dropped", StringComparison.OrdinalIgnoreCase)
        || enrollment.EnrollmentStatus.Name.Equals("Withdrawn", StringComparison.OrdinalIgnoreCase))
    .Select(enrollment => new
    {
        StudentNumber = enrollment.Student.StudentNumber,
        CourseCode = enrollment.Section.Course.Code,
        Status = enrollment.EnrollmentStatus.Name,
        EnrolledOn = enrollment.EnrolledAtUtc
    })
    .OrderBy(row => row.StudentNumber);
Console.WriteLine("Q18 Results:");
foreach (var row in q18)
    Console.WriteLine($"{row.StudentNumber} | {row.CourseCode} | {row.Status} | {row.EnrolledOn:yyyy-MM-dd}");

// Q19
var q19 = db.AttemptAnswerList
    .Where(answer => answer.SelectedChoiceId.HasValue && answer.SelectedChoice is not null)
    .GroupBy(answer => answer.Question)
    .Select(group => new
    {
        QuestionId = group.Key.Id,
        Prompt = group.Key.Prompt.Length > 30 ? group.Key.Prompt[..30] + "..." : group.Key.Prompt,
        AnswersCount = group.Count(),
        CorrectCount = group.Count(answer => answer.SelectedChoice!.IsCorrect)
    })
    .Where(row => row.AnswersCount >= 50)
    .Select(row => new
    {
        row.QuestionId,
        row.Prompt,
        row.AnswersCount,
        CorrectPercent = (decimal)row.CorrectCount * 100m / row.AnswersCount
    })
    .OrderBy(row => row.CorrectPercent)
    .ThenByDescending(row => row.AnswersCount)
    .Take(10);
Console.WriteLine("Q19 Results:");
foreach (var row in q19)
    Console.WriteLine($"{row.QuestionId} | {row.Prompt} | {row.AnswersCount} | {row.CorrectPercent:F1}%");

// Q20
var q20 = db.ProgramMembershipList
    .Where(membership => membership.IsActive && !membership.IsDeleted)
    .Select(membership => new
    {
        ProgramCode = membership.Program.Code,
        Student = membership.Student,
        FirstTermCourses = membership.Program.ProgramCourses
            .Where(programCourse => programCourse.IsRequired && programCourse.RecommendedTerm == 1)
            .ToList()
    })
    .Where(entry => entry.FirstTermCourses.Count > 0
        && entry.FirstTermCourses.All(requiredCourse =>
            entry.Student.Enrollments.Any(enrollment =>
                enrollment.Section.CourseId == requiredCourse.CourseId
                && enrollment.FinalScore.HasValue
                && enrollment.FinalScore.Value >= requiredCourse.Course.PassingScore)))
    .Select(entry => new
    {
        entry.ProgramCode,
        StudentNumber = entry.Student.StudentNumber,
        StudentName = $"{entry.Student.User.FirstName} {entry.Student.User.LastName}",
        FirstTermCoursesCount = entry.FirstTermCourses.Count
    })
    .OrderBy(row => row.ProgramCode)
    .ThenBy(row => row.StudentNumber);
Console.WriteLine("Q20 Results:");
foreach (var row in q20)
    Console.WriteLine($"{row.ProgramCode} | {row.StudentNumber} | {row.StudentName} | {row.FirstTermCoursesCount}");
