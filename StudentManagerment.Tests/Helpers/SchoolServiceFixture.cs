using Microsoft.AspNetCore.Identity;
using StudentManagerment.Data;
using StudentManagerment.Models;
using StudentManagerment.Repositories;
using StudentManagerment.Services;

namespace StudentManagerment.Tests.Helpers;

public sealed class SchoolServiceFixture : IDisposable
{
    private readonly TempDirectoryScope _temp = new();

    public CsvSchoolData Data { get; }
    public IStudentRepository StudentRepo { get; }
    public ICourseRepository CourseRepo { get; }
    public IInstructorRepository InstructorRepo { get; }
    public IUserRepository UserRepo { get; }
    public IPasswordHasher<User> PasswordHasher { get; }
    public IJwtTokenService JwtTokens { get; }
    public IStudentService StudentService { get; }
    public ICourseService CourseService { get; }
    public IInstructorService InstructorService { get; }
    public IAccountService AccountService { get; }

    public SchoolServiceFixture()
    {
        Data = new CsvSchoolData(_temp.Path);
        StudentRepo = new StudentRepository(Data);
        CourseRepo = new CourseRepository(Data);
        InstructorRepo = new InstructorRepository(Data);
        UserRepo = new UserRepository(Data);
        PasswordHasher = new PasswordHasher<User>();
        JwtTokens = new JwtTokenService(new JwtTokenOptions(
            TestSchoolWebAppFactory.DefaultSigningKey,
            "StudentManagerment.Tests",
            "StudentManagerment.Tests.Client",
            60));

        StudentService = new StudentService(StudentRepo, CourseRepo);
        CourseService = new CourseService(CourseRepo, InstructorRepo, StudentRepo, Data);
        InstructorService = new InstructorService(InstructorRepo, CourseRepo, UserRepo);
        AccountService = new AccountService(UserRepo, PasswordHasher, JwtTokens, StudentRepo, InstructorRepo);
    }

    public void Dispose() => _temp.Dispose();
}
