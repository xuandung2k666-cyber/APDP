using StudentManagerment.Data;
using StudentManagerment.Models;

namespace StudentManagerment.Repositories;

public sealed class UserRepository(CsvSchoolData data) : IUserRepository
{
    public IReadOnlyList<User> GetAll()
    {
        lock (data.SyncRoot)
        {
            return data.Users.Select(Clone).ToList();
        }
    }

    public User? GetById(int id)
    {
        lock (data.SyncRoot)
        {
            var user = data.Users.FirstOrDefault(item => item.Id == id);
            return user is null ? null : Clone(user);
        }
    }

    public User? GetByEmail(string email)
    {
        lock (data.SyncRoot)
        {
            var user = data.Users.FirstOrDefault(item =>
                item.Email.Equals(email, StringComparison.OrdinalIgnoreCase));
            return user is null ? null : Clone(user);
        }
    }

    public void Add(User user)
    {
        lock (data.SyncRoot)
        {
            if (data.Users.Any(item =>
                    item.Email.Equals(user.Email, StringComparison.OrdinalIgnoreCase)))
            {
                throw new InvalidOperationException("Email is already registered.");
            }

            var updated = data.Users.Select(Clone).ToList();
            var id = updated.Count == 0 ? 1 : updated.Max(item => item.Id) + 1;
            var storedUser = Clone(user);
            storedUser.Id = id;
            updated.Add(storedUser);
            data.SaveUsers(updated);
            data.Users = updated;
            user.Id = id;
        }
    }

    public void Update(User user)
    {
        lock (data.SyncRoot)
        {
            var updated = data.Users.Select(Clone).ToList();
            var index = updated.FindIndex(item => item.Id == user.Id);
            if (index < 0)
            {
                throw new InvalidOperationException("The account does not exist.");
            }

            updated[index] = Clone(user);
            data.SaveUsers(updated);
            data.Users = updated;
        }
    }

    public void Delete(int id)
    {
        lock (data.SyncRoot)
        {
            var updated = data.Users.Where(item => item.Id != id).Select(Clone).ToList();
            data.SaveUsers(updated);
            data.Users = updated;
        }
    }

    private static User Clone(User user) => new()
    {
        Id = user.Id,
        Email = user.Email,
        DisplayName = user.DisplayName,
        PasswordHash = user.PasswordHash,
        Role = user.Role,
        StudentId = user.StudentId,
        InstructorId = user.InstructorId
    };
}
