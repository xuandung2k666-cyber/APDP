using System.Globalization;
using StudentManagerment.Models;

namespace StudentManagerment.Data;

public sealed class CsvSchoolData
{
    private readonly string _directory;

    private static readonly string[] StudentHeaders =
        ["Id", "StudentCode", "FullName", "Email", "DateOfBirth", "CourseId"];
    private static readonly string[] CourseHeaders =
        ["Id", "CourseCode", "Name", "InstructorId", "Capacity"];
    private static readonly string[] InstructorHeaders =
        ["Id", "FullName", "Email", "Department"];
    private static readonly string[] UserHeaders =
        ["Id", "Email", "DisplayName", "PasswordHash", "Role", "StudentId", "InstructorId"];
    private static readonly string[] GradeHeaders =
        ["StudentId", "CourseId", "MidtermScore", "FinalScore"];
    private static readonly string[] AssignmentHeaders =
        ["Id", "CourseId", "Title", "Description", "DueDate", "MaxScore"];
    private static readonly string[] SubmissionHeaders =
        ["Id", "AssignmentId", "StudentId", "SubmittedAt", "Content", "Score", "Feedback"];
    private static readonly string[] MessageHeaders =
        ["Id", "SenderUserId", "RecipientUserId", "Subject", "Body", "SentAt", "IsRead"];
    private static readonly string[] EnrollmentHeaders =
        ["StudentId", "CourseId"];

    internal object SyncRoot { get; } = new();
    internal List<Student> Students { get; set; }
    internal List<Course> Courses { get; set; }
    internal List<Instructor> Instructors { get; set; }
    internal List<User> Users { get; set; }
    internal List<Grade> Grades { get; set; }
    internal List<Assignment> Assignments { get; set; }
    internal List<Submission> Submissions { get; set; }
    internal List<Message> Messages { get; set; }
    internal List<Enrollment> Enrollments { get; set; }

    public CsvSchoolData(string directory)
    {
        _directory = Path.GetFullPath(directory);
        Directory.CreateDirectory(_directory);

        Students = Load(
            Path.Combine(_directory, "students.csv"),
            StudentHeaders,
            row => new Student
            {
                Id = ParseInt(row[0], "student Id"),
                StudentCode = row[1],
                FullName = row[2],
                Email = row[3],
                DateOfBirth = DateTime.ParseExact(row[4], "yyyy-MM-dd", CultureInfo.InvariantCulture),
                CourseId = ParseNullableInt(row[5], "student CourseId")
            },
            [
                new() { Id = 1, StudentCode = "SV001", FullName = "Nguyễn Minh Anh", Email = "minhanh@example.com", DateOfBirth = new DateTime(2004, 3, 12), CourseId = 1 },
                new() { Id = 2, StudentCode = "SV002", FullName = "Trần Hoàng Nam", Email = "hoangnam@example.com", DateOfBirth = new DateTime(2003, 9, 5), CourseId = 2 },
                new() { Id = 3, StudentCode = "SV003", FullName = "Lê Thu Hà", Email = "thuha@example.com", DateOfBirth = new DateTime(2004, 6, 21), CourseId = 1 }
            ],
            SaveStudents);

        Courses = Load(
            Path.Combine(_directory, "courses.csv"),
            CourseHeaders,
            row => new Course
            {
                Id = ParseInt(row[0], "course Id"),
                CourseCode = row[1],
                Name = row[2],
                InstructorId = ParseInt(row[3], "course InstructorId"),
                Capacity = ParseInt(row[4], "course Capacity")
            },
            [
                new() { Id = 1, CourseCode = "CS101", Name = "Lập trình C# cơ bản", InstructorId = 1, Capacity = 30 },
                new() { Id = 2, CourseCode = "DB201", Name = "Cơ sở dữ liệu", InstructorId = 2, Capacity = 25 }
            ],
            SaveCourses);

        Instructors = Load(
            Path.Combine(_directory, "instructors.csv"),
            InstructorHeaders,
            row => new Instructor
            {
                Id = ParseInt(row[0], "instructor Id"),
                FullName = row[1],
                Email = row[2],
                Department = row[3]
            },
            [
                new() { Id = 1, FullName = "Phạm Quốc Bảo", Email = "quocbao@example.com", Department = "Công nghệ thông tin" },
                new() { Id = 2, FullName = "Đỗ Thanh Tùng", Email = "thanhtung@example.com", Department = "Hệ thống thông tin" }
            ],
            SaveInstructors);

        Users = Load(
            Path.Combine(_directory, "users.csv"),
            UserHeaders,
            row => new User
            {
                Id = ParseInt(row[0], "user Id"),
                Email = row[1],
                DisplayName = row[2],
                PasswordHash = row[3],
                Role = row[4],
                StudentId = ParseNullableInt(row[5], "user StudentId"),
                InstructorId = ParseNullableInt(row[6], "user InstructorId")
            },
            [],
            SaveUsers);
        Grades = Load(
            Path.Combine(_directory, "grades.csv"),
            GradeHeaders,
            row => new Grade
            {
                StudentId = ParseInt(row[0], "grade StudentId"),
                CourseId = ParseInt(row[1], "grade CourseId"),
                MidtermScore = ParseDouble(row[2], "grade MidtermScore"),
                FinalScore = ParseDouble(row[3], "grade FinalScore")
            },
            [],
            SaveGrades);
        Assignments = Load(
            Path.Combine(_directory, "assignments.csv"),
            AssignmentHeaders,
            row => new Assignment
            {
                Id = ParseInt(row[0], "assignment Id"),
                CourseId = ParseInt(row[1], "assignment CourseId"),
                Title = row[2],
                Description = row[3],
                DueDate = DateTime.ParseExact(row[4], "yyyy-MM-dd", CultureInfo.InvariantCulture),
                MaxScore = ParseDouble(row[5], "assignment MaxScore")
            },
            [],
            SaveAssignments);
        Submissions = Load(
            Path.Combine(_directory, "submissions.csv"),
            SubmissionHeaders,
            row => new Submission
            {
                Id = ParseInt(row[0], "submission Id"),
                AssignmentId = ParseInt(row[1], "submission AssignmentId"),
                StudentId = ParseInt(row[2], "submission StudentId"),
                SubmittedAt = DateTime.Parse(row[3], CultureInfo.InvariantCulture),
                Content = row[4],
                Score = ParseNullableDouble(row[5], "submission Score"),
                Feedback = row[6]
            },
            [],
            SaveSubmissions);
        Messages = Load(
            Path.Combine(_directory, "messages.csv"),
            MessageHeaders,
            row => new Message
            {
                Id = ParseInt(row[0], "message Id"),
                SenderUserId = ParseInt(row[1], "message SenderUserId"),
                RecipientUserId = ParseInt(row[2], "message RecipientUserId"),
                Subject = row[3],
                Body = row[4],
                SentAt = DateTime.Parse(row[5], CultureInfo.InvariantCulture),
                IsRead = bool.Parse(row[6])
            },
            [],
            SaveMessages);
        Enrollments = Load(
            Path.Combine(_directory, "enrollments.csv"),
            EnrollmentHeaders,
            row => new Enrollment
            {
                StudentId = ParseInt(row[0], "enrollment StudentId"),
                CourseId = ParseInt(row[1], "enrollment CourseId")
            },
            [],
            SaveEnrollments);

        var legacyEnrollments = Students
            .Where(student => student.CourseId.HasValue)
            .Select(student => new Enrollment
            {
                StudentId = student.Id,
                CourseId = student.CourseId!.Value
            })
            .Where(enrollment => !Enrollments.Any(item =>
                item.StudentId == enrollment.StudentId && item.CourseId == enrollment.CourseId))
            .ToList();
        if (legacyEnrollments.Count > 0)
        {
            Enrollments.AddRange(legacyEnrollments);
            SaveEnrollments(Enrollments);
        }
    }

    internal void SaveStudents(IEnumerable<Student> students) =>
        Save("students.csv", StudentHeaders, students, student =>
        [
            student.Id.ToString(CultureInfo.InvariantCulture),
            student.StudentCode,
            student.FullName,
            student.Email,
            student.DateOfBirth.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            FormatNullableInt(student.CourseId)
        ]);

    internal void SaveCourses(IEnumerable<Course> courses) =>
        Save("courses.csv", CourseHeaders, courses, course =>
        [
            course.Id.ToString(CultureInfo.InvariantCulture),
            course.CourseCode,
            course.Name,
            course.InstructorId.ToString(CultureInfo.InvariantCulture),
            course.Capacity.ToString(CultureInfo.InvariantCulture)
        ]);

    internal void SaveInstructors(IEnumerable<Instructor> instructors) =>
        Save("instructors.csv", InstructorHeaders, instructors, instructor =>
        [
            instructor.Id.ToString(CultureInfo.InvariantCulture),
            instructor.FullName,
            instructor.Email,
            instructor.Department
        ]);

    internal void SaveUsers(IEnumerable<User> users) =>
        Save("users.csv", UserHeaders, users, user =>
        [
            user.Id.ToString(CultureInfo.InvariantCulture),
            user.Email,
            user.DisplayName,
            user.PasswordHash,
            user.Role,
            FormatNullableInt(user.StudentId),
            FormatNullableInt(user.InstructorId)
        ]);
    internal void SaveGrades(IEnumerable<Grade> grades) =>
        Save("grades.csv", GradeHeaders, grades, grade =>
        [
            grade.StudentId.ToString(CultureInfo.InvariantCulture),
            grade.CourseId.ToString(CultureInfo.InvariantCulture),
            grade.MidtermScore.ToString(CultureInfo.InvariantCulture),
            grade.FinalScore.ToString(CultureInfo.InvariantCulture)
        ]);
    internal void SaveAssignments(IEnumerable<Assignment> assignments) =>
        Save("assignments.csv", AssignmentHeaders, assignments, assignment =>
        [
            assignment.Id.ToString(CultureInfo.InvariantCulture),
            assignment.CourseId.ToString(CultureInfo.InvariantCulture),
            assignment.Title,
            assignment.Description,
            assignment.DueDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            assignment.MaxScore.ToString(CultureInfo.InvariantCulture)
        ]);
    internal void SaveSubmissions(IEnumerable<Submission> submissions) =>
        Save("submissions.csv", SubmissionHeaders, submissions, submission =>
        [
            submission.Id.ToString(CultureInfo.InvariantCulture),
            submission.AssignmentId.ToString(CultureInfo.InvariantCulture),
            submission.StudentId.ToString(CultureInfo.InvariantCulture),
            submission.SubmittedAt.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture),
            submission.Content,
            submission.Score?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
            submission.Feedback
        ]);
    internal void SaveMessages(IEnumerable<Message> messages) =>
        Save("messages.csv", MessageHeaders, messages, message =>
        [
            message.Id.ToString(CultureInfo.InvariantCulture),
            message.SenderUserId.ToString(CultureInfo.InvariantCulture),
            message.RecipientUserId.ToString(CultureInfo.InvariantCulture),
            message.Subject,
            message.Body,
            message.SentAt.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture),
            message.IsRead.ToString(CultureInfo.InvariantCulture)
        ]);
    internal void SaveEnrollments(IEnumerable<Enrollment> enrollments) =>
        Save("enrollments.csv", EnrollmentHeaders, enrollments, enrollment =>
        [
            enrollment.StudentId.ToString(CultureInfo.InvariantCulture),
            enrollment.CourseId.ToString(CultureInfo.InvariantCulture)
        ]);

    private static List<T> Load<T>(
        string path,
        IReadOnlyList<string> headers,
        Func<string[], T> parse,
        List<T> initialValues,
        Action<IEnumerable<T>> save)
    {
        if (!File.Exists(path))
        {
            save(initialValues);
            return initialValues;
        }

        var records = CsvFile.Read(path);
        if (records.Count == 0 || !records[0].SequenceEqual(headers, StringComparer.Ordinal))
        {
            throw new InvalidDataException($"CSV file '{path}' has a missing or invalid header.");
        }

        var result = new List<T>(records.Count - 1);
        for (var index = 1; index < records.Count; index++)
        {
            var row = records[index];
            if (row.Length != headers.Count)
            {
                throw new InvalidDataException($"CSV file '{path}' has an invalid field count on record {index + 1}.");
            }

            try
            {
                result.Add(parse(row));
            }
            catch (Exception exception) when (exception is FormatException or OverflowException or ArgumentException)
            {
                throw new InvalidDataException($"CSV file '{path}' has invalid data on record {index + 1}.", exception);
            }
        }

        return result;
    }

    private void Save<T>(
        string fileName,
        IReadOnlyList<string> headers,
        IEnumerable<T> rows,
        Func<T, string[]> serialize)
    {
        SaveToPath(Path.Combine(_directory, fileName), headers, rows, serialize);
    }

    private void SaveToPath<T>(
        string path,
        IReadOnlyList<string> headers,
        IEnumerable<T> rows,
        Func<T, string[]> serialize)
    {
        CsvFile.Write(path, headers, rows.Select(serialize));
    }

    private static int ParseInt(string value, string field) =>
        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result)
            ? result
            : throw new FormatException($"Invalid integer in {field}.");

    private static int? ParseNullableInt(string value, string field) =>
        string.IsNullOrEmpty(value) ? null : ParseInt(value, field);

    private static double ParseDouble(string value, string field) =>
        double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var result)
            ? result
            : throw new FormatException($"Invalid decimal in {field}.");

    private static double? ParseNullableDouble(string value, string field) =>
        string.IsNullOrEmpty(value) ? null : ParseDouble(value, field);

    private static string FormatNullableInt(int? value) =>
        value?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
}
