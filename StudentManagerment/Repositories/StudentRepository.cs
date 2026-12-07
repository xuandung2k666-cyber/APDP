using StudentManagerment.Data;
using StudentManagerment.Models;

namespace StudentManagerment.Repositories;

public sealed class StudentRepository(CsvSchoolData data) : IStudentRepository
{
    public IReadOnlyList<Student> GetAll()
    {
        lock (data.SyncRoot)
        {
            return data.Students.Select(Clone).ToList();
        }
    }

    public Student? GetById(int id)
    {
        lock (data.SyncRoot)
        {
            var student = data.Students.FirstOrDefault(item => item.Id == id);
            return student is null ? null : Clone(student);
        }
    }

    public void Add(Student student)
    {
        lock (data.SyncRoot)
        {
            var updated = data.Students.Select(Clone).ToList();
            var id = updated.Count == 0 ? 1 : updated.Max(item => item.Id) + 1;
            updated.Add(new Student
            {
                Id = id,
                StudentCode = student.StudentCode,
                FullName = student.FullName,
                Email = student.Email,
                DateOfBirth = student.DateOfBirth,
                CourseId = student.CourseId
            });
            data.SaveStudents(updated);
            data.Students = updated;
            student.Id = id;
        }
    }

    public void Update(Student student)
    {
        lock (data.SyncRoot)
        {
            var updated = data.Students.Select(Clone).ToList();
            var index = updated.FindIndex(item => item.Id == student.Id);
            if (index >= 0)
            {
                updated[index] = Clone(student);
                data.SaveStudents(updated);
                data.Students = updated;
            }
        }
    }

    public bool Delete(int id)
    {
        lock (data.SyncRoot)
        {
            var updated = data.Students.Select(Clone).ToList();
            if (updated.RemoveAll(student => student.Id == id) != 0)
            {
                data.SaveStudents(updated);
                data.Students = updated;
                return true;
            }

            return false;
        }
    }

    private static Student Clone(Student student) => new()
    {
        Id = student.Id,
        StudentCode = student.StudentCode,
        FullName = student.FullName,
        Email = student.Email,
        DateOfBirth = student.DateOfBirth,
        CourseId = student.CourseId
    };
}
