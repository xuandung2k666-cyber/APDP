using StudentManagerment.Models;
using StudentManagerment.Services;
using StudentManagerment.Tests.Helpers;

namespace StudentManagerment.Tests.Services;

public sealed class InstructorServiceTests
{
    [Fact]
    public void CreateUpdateDelete_SucceedsAndSyncsMatchingLecturerUser()
    {
        using var fixture = new SchoolServiceFixture();

        var existingUser = new User
        {
            Email = "lecturer.sync@example.com",
            DisplayName = "Lecturer Sync",
            PasswordHash = "hash",
            Role = AccountRole.Lecturer
        };
        fixture.UserRepo.Add(existingUser);

        var instructor = new Instructor
        {
            FullName = "Lecturer Sync",
            Email = "lecturer.sync@example.com",
            Department = "Computer Science"
        };
        fixture.InstructorService.Create(instructor);

        Assert.Equal(instructor.Id, fixture.UserRepo.GetById(existingUser.Id)!.InstructorId);

        instructor.Department = "AI";
        fixture.InstructorService.Update(instructor);
        Assert.Equal("AI", fixture.InstructorService.GetById(instructor.Id)?.Department);

        fixture.InstructorService.Delete(instructor.Id);
        Assert.Null(fixture.InstructorService.GetById(instructor.Id));
    }

    [Fact]
    public void Create_ThrowsSchoolRuleException_WhenEmailAlreadyExists()
    {
        using var fixture = new SchoolServiceFixture();

        Assert.Throws<SchoolRuleException>(() => fixture.InstructorService.Create(new Instructor
        {
            FullName = "Dup",
            Email = "QUOCBAO@EXAMPLE.COM",
            Department = "IT"
        }));
    }

    [Fact]
    public void Delete_ThrowsSchoolRuleException_WhenInstructorTeachesCourse()
    {
        using var fixture = new SchoolServiceFixture();

        Assert.Throws<SchoolRuleException>(() => fixture.InstructorService.Delete(1));
    }
}
