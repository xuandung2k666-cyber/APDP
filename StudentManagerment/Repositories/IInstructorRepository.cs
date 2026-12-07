using StudentManagerment.Models;

namespace StudentManagerment.Repositories;

public interface IInstructorRepository
{
    IReadOnlyList<Instructor> GetAll();
    Instructor? GetById(int id);
    void Add(Instructor instructor);
    void Update(Instructor instructor);
    bool Delete(int id);
}
