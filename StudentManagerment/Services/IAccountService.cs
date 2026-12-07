using StudentManagerment.Models;

namespace StudentManagerment.Services;

public interface IAccountService
{
    User RegisterStudent(string displayName, string email, string password, DateTime dateOfBirth);
    User RegisterLecturer(string displayName, string email, string password);
    TokenResult Login(string email, string password);
    User CreateUser(string displayName, string email, string password, string role, int? studentId, int? instructorId);
    IReadOnlyList<User> GetUsers();
    void ChangePassword(int userId, string currentPassword, string newPassword);
    User? GetUser(int userId);
    Student? EnsureStudentProfile(int userId);
    Instructor? EnsureInstructorProfile(int userId);
    void EnsureAllLecturerProfiles();
    void UpdateUser(int userId, string displayName, string email, string role, int? studentId, int? instructorId);
    void ResetPassword(int userId, string newPassword);
    void DeleteUser(int userId);
    void EnsureBootstrapAdmin(string email, string password, string displayName);
}
