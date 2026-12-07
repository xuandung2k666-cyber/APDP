using StudentManagerment.Models;

namespace StudentManagerment.Services;

public interface IInstructorService
{
    IReadOnlyList<Instructor> GetAll();
    Instructor? GetById(int id);
    void Create(Instructor instructor);
    void Update(Instructor instructor);
    void Delete(int id);
}
