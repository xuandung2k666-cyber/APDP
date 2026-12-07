using StudentManagerment.Models;

namespace StudentManagerment.Services;

public interface IStudentService
{
    IReadOnlyList<Student> GetAll();
    Student? GetById(int id);
    void Create(Student student);
    void Update(Student student);
    void Delete(int id);
}
