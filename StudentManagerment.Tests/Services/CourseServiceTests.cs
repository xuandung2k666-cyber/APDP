using StudentManagerment.Models;
using StudentManagerment.Services;
using StudentManagerment.Tests.Helpers;

namespace StudentManagerment.Tests.Services;

public sealed class CourseServiceTests
{
    [Fact]
    public void CreateUpdateDelete_SucceedsForValidCourse()
    {
        using var fixture = new SchoolServiceFixture();
        var course = new Course
        {
            CourseCode = "TEST101",
            Name = "Automated Testing",
            InstructorId = 1,
            Capacity = 15
        };

        fixture.CourseService.Create(course);
        Assert.True(course.Id > 0);

        course.Name = "Automated Testing Advanced";
        fixture.CourseService.Update(course);
        Assert.Equal("Automated Testing Advanced", fixture.CourseService.GetById(course.Id)?.Name);

        fixture.CourseService.Delete(course.Id);
        Assert.Null(fixture.CourseService.GetById(course.Id));
    }

    [Fact]
    public void Create_ThrowsSchoolRuleException_WhenCourseCodeExistsOrInstructorMissingOrCapacityInvalid()
    {
        using var fixture = new SchoolServiceFixture();

        Assert.Throws<SchoolRuleException>(() => fixture.CourseService.Create(new Course
        {
            CourseCode = "cs101",
            Name = "Duplicate Code",
            InstructorId = 1,
            Capacity = 10
        }));

        Assert.Throws<SchoolRuleException>(() => fixture.CourseService.Create(new Course
        {
            CourseCode = "NEW101",
            Name = "Missing Instructor",
            InstructorId = 999,
            Capacity = 10
        }));

        Assert.Throws<SchoolRuleException>(() => fixture.CourseService.Create(new Course
        {
            CourseCode = "NEW102",
            Name = "Zero Capacity",
            InstructorId = 1,
            Capacity = 0
        }));
    }

    [Fact]
    public void Update_ThrowsSchoolRuleException_WhenCapacityIsLessThanEnrolledStudents()
    {
        using var fixture = new SchoolServiceFixture();
        // Seeded course 1 has 2 enrolled students (SV001 and SV003).
        var course = fixture.CourseService.GetById(1)!;
        course.Capacity = 1;

        Assert.Throws<SchoolRuleException>(() => fixture.CourseService.Update(course));
    }

    [Fact]
    public void Delete_ThrowsSchoolRuleException_WhenCourseHasEnrolledStudents()
    {
        using var fixture = new SchoolServiceFixture();

        Assert.Throws<SchoolRuleException>(() => fixture.CourseService.Delete(1));
    }
}
