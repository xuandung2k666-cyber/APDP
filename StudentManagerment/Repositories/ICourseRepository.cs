using StudentManagerment.Models;

namespace StudentManagerment.Repositories;

public interface ICourseRepository
{
    IReadOnlyList<Course> GetAll();
    Course? GetById(int id);
    void Add(Course course);
    void Update(Course course);
    bool Delete(int id);
}
