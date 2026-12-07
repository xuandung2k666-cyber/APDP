using StudentManagerment.Models;

namespace StudentManagerment.Repositories;

public interface IStudentRepository
{
    IReadOnlyList<Student> GetAll();
    Student? GetById(int id);
    void Add(Student student);
    void Update(Student student);
    bool Delete(int id);
}
