using StudentManagerment.Data;
using StudentManagerment.Models;
using StudentManagerment.Repositories;
using StudentManagerment.Tests.Helpers;

namespace StudentManagerment.Tests.Repositories;

public sealed class RepositoryTests
{
    [Fact]
    public void StudentRepository_CrudAndCloningIsolation_WorksCorrectly()
    {
        using var temp = new TempDirectoryScope();
        var data = new CsvSchoolData(temp.Path);
        var repo = new StudentRepository(data);

        var added = new Student
        {
            StudentCode = "SV099",
            FullName = "Le Van Test",
            Email = "test@example.com",
            DateOfBirth = new DateTime(2004, 1, 15),
            CourseId = 1
        };
        repo.Add(added);

        Assert.Equal(4, added.Id);
        var fetched = repo.GetById(added.Id);
        Assert.NotNull(fetched);

        // Mutating the fetched clone should not alter persisted state without Update().
        fetched.FullName = "Mutated Name";
        Assert.Equal("Le Van Test", repo.GetById(added.Id)!.FullName);

        fetched.FullName = "Updated Name";
        repo.Update(fetched);
        Assert.Equal("Updated Name", repo.GetById(added.Id)!.FullName);

        Assert.True(repo.Delete(added.Id));
        Assert.False(repo.Delete(added.Id));
        Assert.Null(repo.GetById(added.Id));
    }

    [Fact]
    public void CourseRepository_Crud_WorksCorrectly()
    {
        using var temp = new TempDirectoryScope();
        var data = new CsvSchoolData(temp.Path);
        var repo = new CourseRepository(data);

        var course = new Course
        {
            CourseCode = "SE301",
            Name = "Software Testing",
            InstructorId = 1,
            Capacity = 40
        };
        repo.Add(course);

        Assert.Equal(3, course.Id);
        var loaded = repo.GetById(course.Id);
        Assert.NotNull(loaded);
        Assert.Equal("SE301", loaded.CourseCode);

        loaded.Capacity = 50;
        repo.Update(loaded);
        Assert.Equal(50, repo.GetById(course.Id)!.Capacity);

        Assert.True(repo.Delete(course.Id));
        Assert.Null(repo.GetById(course.Id));
    }

    [Fact]
    public void InstructorRepository_Crud_WorksCorrectly()
    {
        using var temp = new TempDirectoryScope();
        var data = new CsvSchoolData(temp.Path);
        var repo = new InstructorRepository(data);

        var instructor = new Instructor
        {
            FullName = "Tran Thi Giang",
            Email = "giang@example.com",
            Department = "Software Engineering"
        };
        repo.Add(instructor);

        Assert.Equal(3, instructor.Id);
        var loaded = repo.GetById(instructor.Id);
        Assert.NotNull(loaded);

        loaded.Department = "Data Science";
        repo.Update(loaded);
        Assert.Equal("Data Science", repo.GetById(instructor.Id)!.Department);

        Assert.True(repo.Delete(instructor.Id));
        Assert.Null(repo.GetById(instructor.Id));
    }

    [Fact]
    public void UserRepository_EnforcesUniqueEmailAndCaseInsensitiveLookup()
    {
        using var temp = new TempDirectoryScope();
        var data = new CsvSchoolData(temp.Path);
        var repo = new UserRepository(data);

        var user = new User
        {
            Email = "user1@example.com",
            DisplayName = "User One",
            PasswordHash = "hash",
            Role = AccountRole.Student,
            StudentId = 1
        };
        repo.Add(user);

        Assert.Equal(1, user.Id);
        Assert.NotNull(repo.GetByEmail("USER1@EXAMPLE.COM"));

        var duplicate = new User
        {
            Email = "USER1@example.com",
            DisplayName = "Duplicate",
            PasswordHash = "hash",
            Role = AccountRole.Student
        };
        Assert.Throws<InvalidOperationException>(() => repo.Add(duplicate));

        user.DisplayName = "Updated User";
        repo.Update(user);
        Assert.Equal("Updated User", repo.GetById(user.Id)!.DisplayName);

        repo.Delete(user.Id);
        Assert.Null(repo.GetById(user.Id));
    }
}
