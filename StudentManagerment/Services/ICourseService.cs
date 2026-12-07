using StudentManagerment.Models;

namespace StudentManagerment.Services;

public interface ICourseService
{
    IReadOnlyList<Course> GetAll();
    Course? GetById(int id);
    void Create(Course course);
    void Update(Course course);
    void Delete(int id);
}
