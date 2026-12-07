using StudentManagerment.Models;
using StudentManagerment.Repositories;
using StudentManagerment.Data;

namespace StudentManagerment.Services;

public sealed class CourseService(
    ICourseRepository courses,
    IInstructorRepository instructors,
    IStudentRepository students,
    CsvSchoolData data) : ICourseService
{
    public IReadOnlyList<Course> GetAll() => courses.GetAll();

    public Course? GetById(int id) => courses.GetById(id);

    public void Create(Course course)
    {
        Validate(course);
        courses.Add(course);
    }

    public void Update(Course course)
    {
        if (courses.GetById(course.Id) is null)
        {
            throw new SchoolRuleException("Không tìm thấy khóa học cần cập nhật.");
        }

        Validate(course);
        courses.Update(course);
    }

    public void Delete(int id)
    {
        if (data.Enrollments.Any(item => item.CourseId == id)
            || students.GetAll().Any(student => student.CourseId == id))
        {
            throw new SchoolRuleException("Không thể xóa khóa học đang có sinh viên đăng ký.");
        }

        if (!courses.Delete(id))
        {
            throw new SchoolRuleException("Không tìm thấy khóa học cần xóa.");
        }
    }

    private void Validate(Course course)
    {
        if (courses.GetAll().Any(item =>
                item.Id != course.Id &&
                item.CourseCode.Equals(course.CourseCode, StringComparison.OrdinalIgnoreCase)))
        {
            throw new SchoolRuleException("Mã khóa học đã được sử dụng.");
        }

        if (instructors.GetById(course.InstructorId) is null)
        {
            throw new SchoolRuleException("Giảng viên được chọn không tồn tại.");
        }

        if (course.Capacity < 1)
        {
            throw new SchoolRuleException("Sĩ số tối đa phải lớn hơn 0.");
        }

        var enrolled = data.Enrollments.Count(item => item.CourseId == course.Id)
            + students.GetAll().Count(student => student.CourseId == course.Id
                && !data.Enrollments.Any(item => item.StudentId == student.Id && item.CourseId == course.Id));
        if (course.Capacity < enrolled)
        {
            throw new SchoolRuleException($"Sĩ số tối đa không thể nhỏ hơn {enrolled} sinh viên đang đăng ký.");
        }
    }
}
