using StudentManagerment.Data;
using StudentManagerment.Models;

namespace StudentManagerment.Repositories;

public sealed class CourseRepository(CsvSchoolData data) : ICourseRepository
{
    public IReadOnlyList<Course> GetAll()
    {
        lock (data.SyncRoot)
        {
            return data.Courses.Select(Clone).ToList();
        }
    }

    public Course? GetById(int id)
    {
        lock (data.SyncRoot)
        {
            var course = data.Courses.FirstOrDefault(item => item.Id == id);
            return course is null ? null : Clone(course);
        }
    }

    public void Add(Course course)
    {
        lock (data.SyncRoot)
        {
            var updated = data.Courses.Select(Clone).ToList();
            var id = updated.Count == 0 ? 1 : updated.Max(item => item.Id) + 1;
            updated.Add(new Course { Id = id, CourseCode = course.CourseCode, Name = course.Name, InstructorId = course.InstructorId, Capacity = course.Capacity });
            data.SaveCourses(updated);
            data.Courses = updated;
            course.Id = id;
        }
    }

    public void Update(Course course)
    {
        lock (data.SyncRoot)
        {
            var updated = data.Courses.Select(Clone).ToList();
            var index = updated.FindIndex(item => item.Id == course.Id);
            if (index >= 0)
            {
                updated[index] = Clone(course);
                data.SaveCourses(updated);
                data.Courses = updated;
            }
        }
    }

    public bool Delete(int id)
    {
        lock (data.SyncRoot)
        {
            var updated = data.Courses.Select(Clone).ToList();
            if (updated.RemoveAll(course => course.Id == id) != 0)
            {
                data.SaveCourses(updated);
                data.Courses = updated;
                return true;
            }

            return false;
        }
    }

    private static Course Clone(Course course) => new()
    {
        Id = course.Id,
        CourseCode = course.CourseCode,
        Name = course.Name,
        InstructorId = course.InstructorId,
        Capacity = course.Capacity
    };
}
