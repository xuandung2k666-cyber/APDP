using StudentManagerment.Models;
using StudentManagerment.Repositories;

namespace StudentManagerment.Services;

public sealed class InstructorService(
    IInstructorRepository instructors,
    ICourseRepository courses,
    IUserRepository users) : IInstructorService
{
    public IReadOnlyList<Instructor> GetAll() => instructors.GetAll();

    public Instructor? GetById(int id) => instructors.GetById(id);

    public void Create(Instructor instructor)
    {
        Validate(instructor);
        instructors.Add(instructor);
        SyncMatchingLecturerUser(instructor);
    }

    public void Update(Instructor instructor)
    {
        if (instructors.GetById(instructor.Id) is null)
        {
            throw new SchoolRuleException("Không tìm thấy giảng viên cần cập nhật.");
        }

        Validate(instructor);
        instructors.Update(instructor);
        SyncMatchingLecturerUser(instructor);
    }

    private void SyncMatchingLecturerUser(Instructor instructor)
    {
        var matchingUser = users.GetAll().FirstOrDefault(user =>
            AccountRole.Normalize(user.Role) == AccountRole.Lecturer &&
            user.Email.Equals(instructor.Email, StringComparison.OrdinalIgnoreCase));
        if (matchingUser is not null && matchingUser.InstructorId != instructor.Id)
        {
            matchingUser.InstructorId = instructor.Id;
            users.Update(matchingUser);
        }
    }

    public void Delete(int id)
    {
        if (courses.GetAll().Any(course => course.InstructorId == id))
        {
            throw new SchoolRuleException("Không thể xóa giảng viên đang phụ trách khóa học.");
        }

        if (!instructors.Delete(id))
        {
            throw new SchoolRuleException("Không tìm thấy giảng viên cần xóa.");
        }
    }

    private void Validate(Instructor instructor)
    {
        if (instructors.GetAll().Any(item =>
                item.Id != instructor.Id &&
                item.Email.Equals(instructor.Email, StringComparison.OrdinalIgnoreCase)))
        {
            throw new SchoolRuleException("Email giảng viên đã được sử dụng.");
        }
    }
}
