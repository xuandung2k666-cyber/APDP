using StudentManagerment.Models;
using StudentManagerment.Repositories;

namespace StudentManagerment.Services;

public sealed class StudentService(
    IStudentRepository students,
    ICourseRepository courses) : IStudentService
{
    public IReadOnlyList<Student> GetAll() => students.GetAll();

    public Student? GetById(int id) => students.GetById(id);

    public void Create(Student student)
    {
        Validate(student);
        students.Add(student);
    }

    public void Update(Student student)
    {
        if (students.GetById(student.Id) is null)
        {
            throw new SchoolRuleException("Không tìm thấy sinh viên cần cập nhật.");
        }

        Validate(student);
        students.Update(student);
    }

    public void Delete(int id)
    {
        if (!students.Delete(id))
        {
            throw new SchoolRuleException("Không tìm thấy sinh viên cần xóa.");
        }
    }

    private void Validate(Student student)
    {
        if (students.GetAll().Any(item =>
                item.Id != student.Id &&
                (item.StudentCode.Equals(student.StudentCode, StringComparison.OrdinalIgnoreCase) ||
                 item.Email.Equals(student.Email, StringComparison.OrdinalIgnoreCase))))
        {
            throw new SchoolRuleException("Mã sinh viên và email phải là duy nhất.");
        }

        if (student.CourseId is int courseId)
        {
            var course = courses.GetById(courseId)
                ?? throw new SchoolRuleException("Khóa học được chọn không tồn tại.");
            var currentEnrollment = students.GetAll().Count(item => item.CourseId == courseId && item.Id != student.Id);
            if (currentEnrollment >= course.Capacity)
            {
                throw new SchoolRuleException("Khóa học đã đủ số lượng sinh viên.");
            }
        }
    }
}
