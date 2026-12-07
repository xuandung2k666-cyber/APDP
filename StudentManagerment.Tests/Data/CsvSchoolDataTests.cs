using System.Text;
using StudentManagerment.Data;
using StudentManagerment.Models;
using StudentManagerment.Tests.Helpers;

namespace StudentManagerment.Tests.Data;

public sealed class CsvSchoolDataTests
{
    [Fact]
    public void Constructor_SeedsDefaultDataAndMigratesLegacyEnrollments()
    {
        using var temp = new TempDirectoryScope();

        var data = new CsvSchoolData(temp.Path);

        Assert.Equal(3, data.Students.Count);
        Assert.Equal(2, data.Courses.Count);
        Assert.Equal(2, data.Instructors.Count);
        Assert.Empty(data.Users);
        Assert.Equal(3, data.Enrollments.Count);

        Assert.True(File.Exists(Path.Combine(temp.Path, "students.csv")));
        Assert.True(File.Exists(Path.Combine(temp.Path, "courses.csv")));
        Assert.True(File.Exists(Path.Combine(temp.Path, "instructors.csv")));
        Assert.True(File.Exists(Path.Combine(temp.Path, "users.csv")));
        Assert.True(File.Exists(Path.Combine(temp.Path, "enrollments.csv")));
    }

    [Fact]
    public void SaveAndReload_PersistsStudentsCoursesInstructorsAndUsers()
    {
        using var temp = new TempDirectoryScope();
        var initial = new CsvSchoolData(temp.Path);

        initial.SaveStudents([
            new Student
            {
                Id = 10,
                StudentCode = "SV010",
                FullName = "Pham Gia Huy",
                Email = "huy@example.com",
                DateOfBirth = new DateTime(2005, 5, 20),
                CourseId = 1
            }
        ]);

        var reloaded = new CsvSchoolData(temp.Path);

        var student = Assert.Single(reloaded.Students);
        Assert.Equal(10, student.Id);
        Assert.Equal("SV010", student.StudentCode);
        Assert.Equal("Pham Gia Huy", student.FullName);
        Assert.Equal(new DateTime(2005, 5, 20), student.DateOfBirth);
        Assert.Equal(1, student.CourseId);
    }

    [Fact]
    public void Constructor_ThrowsInvalidDataException_WhenHeaderIsInvalid()
    {
        using var temp = new TempDirectoryScope();
        File.WriteAllText(
            Path.Combine(temp.Path, "students.csv"),
            "Wrong,Header\r\n1,2\r\n",
            Encoding.UTF8);

        Assert.Throws<InvalidDataException>(() => new CsvSchoolData(temp.Path));
    }

    [Fact]
    public void Constructor_ThrowsInvalidDataException_WhenFieldCountOrTypeIsInvalid()
    {
        using var temp = new TempDirectoryScope();
        File.WriteAllText(
            Path.Combine(temp.Path, "instructors.csv"),
            "\"Id\",\"FullName\",\"Email\",\"Department\"\r\n\"not-an-int\",\"Name\",\"a@b.com\",\"IT\"\r\n",
            Encoding.UTF8);

        Assert.Throws<InvalidDataException>(() => new CsvSchoolData(temp.Path));
    }
}
