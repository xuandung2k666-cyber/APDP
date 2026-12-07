using StudentManagerment.Models;
using StudentManagerment.Services;
using StudentManagerment.Tests.Helpers;

namespace StudentManagerment.Tests.Services;

public sealed class StudentServiceTests
{
    [Fact]
    public void CreateUpdateDelete_SucceedsForValidStudent()
    {
        using var fixture = new SchoolServiceFixture();
        var student = new Student
        {
            StudentCode = "SV100",
            FullName = "Nguyen Van Moi",
            Email = "moi@example.com",
            DateOfBirth = new DateTime(2004, 8, 10),
            CourseId = 1
        };

        fixture.StudentService.Create(student);
        Assert.True(student.Id > 0);
        Assert.Equal("Nguyen Van Moi", fixture.StudentService.GetById(student.Id)?.FullName);

        student.FullName = "Nguyen Van Updated";
        fixture.StudentService.Update(student);
        Assert.Equal("Nguyen Van Updated", fixture.StudentService.GetById(student.Id)?.FullName);

        fixture.StudentService.Delete(student.Id);
        Assert.Null(fixture.StudentService.GetById(student.Id));
    }

    [Theory]
    [InlineData("SV001", "unique@example.com")]
    [InlineData("sv001", "unique@example.com")]
    [InlineData("SV999", "minhanh@example.com")]
    [InlineData("SV999", "MINHANH@EXAMPLE.COM")]
    public void Create_ThrowsSchoolRuleException_WhenCodeOrEmailDuplicatesExisting(string code, string email)
    {
        using var fixture = new SchoolServiceFixture();

        var ex = Assert.Throws<SchoolRuleException>(() => fixture.StudentService.Create(new Student
        {
            StudentCode = code,
            FullName = "Duplicate",
            Email = email,
            DateOfBirth = new DateTime(2004, 1, 1)
        }));

        Assert.Contains("duy nhất", ex.Message);
    }

    [Fact]
    public void Create_ThrowsSchoolRuleException_WhenCourseDoesNotExist()
    {
        using var fixture = new SchoolServiceFixture();

        Assert.Throws<SchoolRuleException>(() => fixture.StudentService.Create(new Student
        {
            StudentCode = "SV101",
            FullName = "No Course",
            Email = "nocourse@example.com",
            DateOfBirth = new DateTime(2004, 1, 1),
            CourseId = 999
        }));
    }

    [Fact]
    public void Create_ThrowsSchoolRuleException_WhenCourseIsAtCapacity()
    {
        using var fixture = new SchoolServiceFixture();
        var fullCourse = new Course
        {
            CourseCode = "FULL01",
            Name = "Small Course",
            InstructorId = 1,
            Capacity = 1
        };
        fixture.CourseService.Create(fullCourse);

        fixture.StudentService.Create(new Student
        {
            StudentCode = "SV101",
            FullName = "First Student",
            Email = "first@example.com",
            DateOfBirth = new DateTime(2004, 1, 1),
            CourseId = fullCourse.Id
        });

        Assert.Throws<SchoolRuleException>(() => fixture.StudentService.Create(new Student
        {
            StudentCode = "SV102",
            FullName = "Second Student",
            Email = "second@example.com",
            DateOfBirth = new DateTime(2004, 1, 2),
            CourseId = fullCourse.Id
        }));
    }

    [Fact]
    public void UpdateAndDelete_ThrowSchoolRuleException_WhenStudentNotFound()
    {
        using var fixture = new SchoolServiceFixture();

        Assert.Throws<SchoolRuleException>(() => fixture.StudentService.Update(new Student
        {
            Id = 999,
            StudentCode = "SV999",
            FullName = "Ghost",
            Email = "ghost@example.com",
            DateOfBirth = DateTime.Today
        }));

        Assert.Throws<SchoolRuleException>(() => fixture.StudentService.Delete(999));
    }
}
