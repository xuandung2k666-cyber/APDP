using StudentManagerment.Data;
using StudentManagerment.Models;

namespace StudentManagerment.Repositories;

public sealed class InstructorRepository(CsvSchoolData data) : IInstructorRepository
{
    public IReadOnlyList<Instructor> GetAll()
    {
        lock (data.SyncRoot)
        {
            return data.Instructors.Select(Clone).ToList();
        }
    }

    public Instructor? GetById(int id)
    {
        lock (data.SyncRoot)
        {
            var instructor = data.Instructors.FirstOrDefault(item => item.Id == id);
            return instructor is null ? null : Clone(instructor);
        }
    }

    public void Add(Instructor instructor)
    {
        lock (data.SyncRoot)
        {
            var updated = data.Instructors.Select(Clone).ToList();
            var id = updated.Count == 0 ? 1 : updated.Max(item => item.Id) + 1;
            updated.Add(new Instructor { Id = id, FullName = instructor.FullName, Email = instructor.Email, Department = instructor.Department });
            data.SaveInstructors(updated);
            data.Instructors = updated;
            instructor.Id = id;
        }
    }

    public void Update(Instructor instructor)
    {
        lock (data.SyncRoot)
        {
            var updated = data.Instructors.Select(Clone).ToList();
            var index = updated.FindIndex(item => item.Id == instructor.Id);
            if (index >= 0)
            {
                updated[index] = Clone(instructor);
                data.SaveInstructors(updated);
                data.Instructors = updated;
            }
        }
    }

    public bool Delete(int id)
    {
        lock (data.SyncRoot)
        {
            var updated = data.Instructors.Select(Clone).ToList();
            if (updated.RemoveAll(instructor => instructor.Id == id) != 0)
            {
                data.SaveInstructors(updated);
                data.Instructors = updated;
                return true;
            }

            return false;
        }
    }

    private static Instructor Clone(Instructor instructor) => new()
    {
        Id = instructor.Id,
        FullName = instructor.FullName,
        Email = instructor.Email,
        Department = instructor.Department
    };
}
