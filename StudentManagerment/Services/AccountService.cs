using Microsoft.AspNetCore.Identity;
using StudentManagerment.Models;
using StudentManagerment.Repositories;

namespace StudentManagerment.Services;

public sealed class AccountService(
    IUserRepository users,
    IPasswordHasher<User> passwordHasher,
    IJwtTokenService tokens,
    IStudentRepository students,
    IInstructorRepository instructors) : IAccountService
{
    public User RegisterStudent(string displayName, string email, string password, DateTime dateOfBirth) =>
        RegisterStudentProfile(displayName, email, password, dateOfBirth);

    public User RegisterLecturer(string displayName, string email, string password)
    {
        var normalizedEmail = NormalizeEmail(email);
        if (users.GetByEmail(normalizedEmail) is not null)
        {
            throw new AccountRuleException("Email đã được đăng ký.");
        }

        var existingInstructor = instructors.GetAll().FirstOrDefault(item =>
            item.Email.Equals(normalizedEmail, StringComparison.OrdinalIgnoreCase));
        if (existingInstructor is null)
        {
            existingInstructor = new Instructor
            {
                FullName = displayName.Trim(),
                Email = normalizedEmail,
                Department = "Chưa phân khoa"
            };
            instructors.Add(existingInstructor);
        }

        return CreateUser(
            displayName,
            email,
            password,
            AccountRole.Lecturer,
            null,
            existingInstructor.Id);
    }

    private User RegisterStudentProfile(string displayName, string email, string password, DateTime dateOfBirth)
    {
        var normalizedEmail = NormalizeEmail(email);
        if (users.GetByEmail(normalizedEmail) is not null)
        {
            throw new AccountRuleException("Email đã được đăng ký.");
        }

        if (students.GetAll().Any(student =>
                student.Email.Equals(normalizedEmail, StringComparison.OrdinalIgnoreCase)))
        {
            throw new AccountRuleException("Email đã được liên kết với hồ sơ sinh viên.");
        }

        var student = new Student
        {
            StudentCode = CreateStudentCode(),
            FullName = displayName.Trim(),
            Email = normalizedEmail,
            DateOfBirth = dateOfBirth
        };
        students.Add(student);

        return CreateUser(
            displayName,
            email,
            password,
            AccountRole.Student,
            student.Id,
            null);
    }

    private string CreateStudentCode()
    {
        var highestNumber = students.GetAll()
            .Select(student => int.TryParse(
                student.StudentCode.Replace("SV", string.Empty, StringComparison.OrdinalIgnoreCase),
                out var number) ? number : 0)
            .DefaultIfEmpty(0)
            .Max();
        return $"SV{highestNumber + 1:000}";
    }

    public TokenResult Login(string email, string password)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
        {
            throw new AccountRuleException("Email hoặc mật khẩu không chính xác.");
        }

        var user = users.GetByEmail(NormalizeEmail(email));
        if (user is null ||
            passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password) == PasswordVerificationResult.Failed)
        {
            throw new AccountRuleException("Email hoặc mật khẩu không chính xác.");
        }

        if (AccountRole.Normalize(user.Role) == AccountRole.Lecturer)
        {
            EnsureInstructorProfile(user.Id);
            user = users.GetById(user.Id) ?? user;
        }

        return tokens.CreateToken(user);
    }

    public User CreateUser(string displayName, string email, string password, string role, int? studentId, int? instructorId)
        => CreateUser(displayName, email, password, role, studentId, instructorId, minimumPasswordLength: 8);

    private User CreateUser(
        string displayName,
        string email,
        string password,
        string role,
        int? studentId,
        int? instructorId,
        int minimumPasswordLength)
    {
        var normalizedEmail = NormalizeEmail(email);
        var normalizedRole = AccountRole.Normalize(role);
        ValidateCredentials(displayName, normalizedEmail, password, minimumPasswordLength);

        if (!AccountRole.IsValid(normalizedRole))
        {
            throw new AccountRuleException("Loại tài khoản không hợp lệ.");
        }

        if (users.GetByEmail(normalizedEmail) is not null)
        {
            throw new AccountRuleException("Email đã được đăng ký.");
        }

        if (normalizedRole == AccountRole.Student)
        {
            if (instructorId.HasValue)
            {
                throw new AccountRuleException("Tài khoản sinh viên không thể liên kết với giảng viên.");
            }

            if (studentId.HasValue && students.GetById(studentId.Value) is null)
            {
                throw new AccountRuleException("Sinh viên được liên kết không tồn tại.");
            }
        }
        else if (normalizedRole == AccountRole.Lecturer)
        {
            if (studentId.HasValue)
            {
                throw new AccountRuleException("Tài khoản giảng viên không thể liên kết với sinh viên.");
            }

            if (!instructorId.HasValue)
            {
                var instructor = instructors.GetAll().FirstOrDefault(item =>
                    item.Email.Equals(normalizedEmail, StringComparison.OrdinalIgnoreCase));
                if (instructor is null)
                {
                    instructor = new Instructor
                    {
                        FullName = displayName.Trim(),
                        Email = normalizedEmail,
                        Department = "Chưa phân khoa"
                    };
                    instructors.Add(instructor);
                }
                instructorId = instructor.Id;
            }
            else if (instructors.GetById(instructorId.Value) is null)
            {
                throw new AccountRuleException("Giảng viên được liên kết không tồn tại.");
            }
        }
        else if (studentId.HasValue || instructorId.HasValue)
        {
            throw new AccountRuleException("Tài khoản quản trị không liên kết với sinh viên hoặc giảng viên.");
        }

        var user = new User
        {
            Email = normalizedEmail,
            DisplayName = displayName.Trim(),
            Role = normalizedRole,
            StudentId = studentId,
            InstructorId = instructorId
        };
        user.PasswordHash = passwordHasher.HashPassword(user, password);

        try
        {
            users.Add(user);
        }
        catch (InvalidOperationException)
        {
            throw new AccountRuleException("Email đã được đăng ký.");
        }

        return users.GetByEmail(normalizedEmail)
            ?? throw new InvalidOperationException("The account was not available after it was created.");
    }

    public IReadOnlyList<User> GetUsers() => users.GetAll();

    public void ChangePassword(int userId, string currentPassword, string newPassword)
    {
        var user = users.GetById(userId)
            ?? throw new AccountRuleException("Tài khoản không tồn tại.");

        if (passwordHasher.VerifyHashedPassword(user, user.PasswordHash, currentPassword) == PasswordVerificationResult.Failed)
        {
            throw new AccountRuleException("Mật khẩu hiện tại không chính xác.");
        }

        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 8 || newPassword.Length > 128)
        {
            throw new AccountRuleException("Mật khẩu mới phải có từ 8 đến 128 ký tự.");
        }

        user.PasswordHash = passwordHasher.HashPassword(user, newPassword);
        users.Update(user);
    }

    public User? GetUser(int userId) => users.GetById(userId);

    public Student? EnsureStudentProfile(int userId)
    {
        var user = users.GetById(userId);
        if (user is null || user.Role != AccountRole.Student)
        {
            return null;
        }

        Student? student = user.StudentId is int studentId
            ? students.GetById(studentId)
            : null;

        if (student is null)
        {
            student = students.GetAll().FirstOrDefault(item =>
                item.Email.Equals(user.Email, StringComparison.OrdinalIgnoreCase));
        }

        if (student is null)
        {
            var highestNumber = students.GetAll()
                .Select(item => int.TryParse(
                    item.StudentCode.Replace("SV", string.Empty, StringComparison.OrdinalIgnoreCase),
                    out var number) ? number : 0)
                .DefaultIfEmpty(0)
                .Max();

            student = new Student
            {
                StudentCode = $"SV{highestNumber + 1:000}",
                FullName = user.DisplayName.Trim(),
                Email = user.Email,
                DateOfBirth = DateTime.Today.AddYears(-18)
            };
            students.Add(student);
        }

        if (user.StudentId != student.Id)
        {
            user.StudentId = student.Id;
            users.Update(user);
        }

        return student;
    }

    public Instructor? EnsureInstructorProfile(int userId)
    {
        var user = users.GetById(userId);
        if (user is null || AccountRole.Normalize(user.Role) != AccountRole.Lecturer)
        {
            return null;
        }

        var emailMatchedInstructor = instructors.GetAll().FirstOrDefault(item =>
            item.Email.Equals(user.Email, StringComparison.OrdinalIgnoreCase));
        Instructor? instructor = user.InstructorId is int instructorId
            ? instructors.GetById(instructorId)
            : null;

        if (emailMatchedInstructor is not null &&
            (instructor is null || !instructor.Email.Equals(user.Email, StringComparison.OrdinalIgnoreCase)))
        {
            instructor = emailMatchedInstructor;
        }

        if (instructor is null)
        {
            instructor = new Instructor
            {
                FullName = user.DisplayName.Trim(),
                Email = user.Email,
                Department = "Chưa phân khoa"
            };
            instructors.Add(instructor);
        }

        if (user.InstructorId != instructor.Id)
        {
            user.InstructorId = instructor.Id;
            users.Update(user);
        }

        return instructor;
    }

    public void EnsureAllLecturerProfiles()
    {
        foreach (var user in users.GetAll())
        {
            if (AccountRole.Normalize(user.Role) == AccountRole.Lecturer)
            {
                EnsureInstructorProfile(user.Id);
            }
        }
    }

    public void UpdateUser(int userId, string displayName, string email, string role, int? studentId, int? instructorId)
    {
        var user = users.GetById(userId)
            ?? throw new AccountRuleException("Tài khoản không tồn tại.");

        var normalizedEmail = NormalizeEmail(email);
        var normalizedRole = AccountRole.Normalize(role);

        if (string.IsNullOrWhiteSpace(displayName) || displayName.Trim().Length > 100)
        {
            throw new AccountRuleException("Họ tên là bắt buộc và không vượt quá 100 ký tự.");
        }

        if (normalizedEmail.Length > 150 || !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(normalizedEmail))
        {
            throw new AccountRuleException("Email không hợp lệ.");
        }

        var emailOwner = users.GetByEmail(normalizedEmail);
        if (emailOwner is not null && emailOwner.Id != userId)
        {
            throw new AccountRuleException("Email đã được sử dụng.");
        }

        if (!AccountRole.IsValid(normalizedRole))
        {
            throw new AccountRuleException("Loại tài khoản không hợp lệ.");
        }

        if (normalizedRole == AccountRole.Student)
        {
            if (instructorId.HasValue)
            {
                throw new AccountRuleException("Tài khoản sinh viên không thể liên kết với giảng viên.");
            }
            if (studentId.HasValue && students.GetById(studentId.Value) is null)
            {
                throw new AccountRuleException("Sinh viên được liên kết không tồn tại.");
            }
        }
        else if (normalizedRole == AccountRole.Lecturer)
        {
            if (studentId.HasValue)
            {
                throw new AccountRuleException("Tài khoản giảng viên không thể liên kết với sinh viên.");
            }
            if (!instructorId.HasValue)
            {
                var instructor = instructors.GetAll().FirstOrDefault(item =>
                    item.Email.Equals(normalizedEmail, StringComparison.OrdinalIgnoreCase));
                if (instructor is null)
                {
                    instructor = new Instructor
                    {
                        FullName = displayName.Trim(),
                        Email = normalizedEmail,
                        Department = "Chưa phân khoa"
                    };
                    instructors.Add(instructor);
                }
                instructorId = instructor.Id;
            }
            else if (instructors.GetById(instructorId.Value) is null)
            {
                throw new AccountRuleException("Giảng viên được liên kết không tồn tại.");
            }
        }
        else if (normalizedRole == AccountRole.Admin)
        {
            studentId = null;
            instructorId = null;
        }

        user.Email = normalizedEmail;
        user.DisplayName = displayName.Trim();
        user.Role = normalizedRole;
        user.StudentId = studentId;
        user.InstructorId = instructorId;
        users.Update(user);
    }

    public void ResetPassword(int userId, string newPassword)
    {
        var user = users.GetById(userId)
            ?? throw new AccountRuleException("Tài khoản không tồn tại.");

        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 8 || newPassword.Length > 128)
        {
            throw new AccountRuleException("Mật khẩu mới phải có từ 8 đến 128 ký tự.");
        }

        user.PasswordHash = passwordHasher.HashPassword(user, newPassword);
        users.Update(user);
    }

    public void DeleteUser(int userId)
    {
        var user = users.GetById(userId)
            ?? throw new AccountRuleException("Tài khoản không tồn tại.");

        if (user.Role == AccountRole.Admin)
        {
            throw new AccountRuleException("Không thể xóa tài khoản quản trị.");
        }

        users.Delete(userId);
    }

    public void EnsureBootstrapAdmin(string email, string password, string displayName)
    {
        var normalizedEmail = NormalizeEmail(email);
        var existing = users.GetByEmail(normalizedEmail);
        if (existing is not null)
        {
            if (existing.Role != AccountRole.Admin)
            {
                throw new InvalidOperationException("Bootstrap admin email is already used by a non-admin account.");
            }

            return;
        }

        CreateUser(displayName, normalizedEmail, password, AccountRole.Admin, null, null, minimumPasswordLength: 6);
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    private static void ValidateCredentials(string displayName, string email, string password, int minimumPasswordLength)
    {
        if (string.IsNullOrWhiteSpace(displayName) || displayName.Trim().Length > 100)
        {
            throw new AccountRuleException("Họ tên là bắt buộc và không vượt quá 100 ký tự.");
        }

        if (email.Length > 150 || !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email))
        {
            throw new AccountRuleException("Email không hợp lệ.");
        }

        if (password.Length < minimumPasswordLength || password.Length > 128)
        {
            throw new AccountRuleException($"Mật khẩu phải có từ {minimumPasswordLength} đến 128 ký tự.");
        }
    }
}
