# Quản lý đào tạo

Ứng dụng ASP.NET Core MVC quản lý sinh viên, khóa học và giảng viên. Chạy bằng .NET 9:

```powershell
dotnet user-secrets init
dotnet user-secrets set "Jwt:SigningKey" "<random-secret-at-least-32-utf8-bytes>"
dotnet run
```

Mở URL được in trong terminal. Không đưa signing key hoặc mật khẩu quản trị vào source control. Môi trường triển khai có thể dùng biến môi trường `Jwt__SigningKey`, `AdminSeed__Email` và `AdminSeed__Password`. Signing key phải có ít nhất 32 byte UTF-8; issuer/audience có thể cấu hình qua `Jwt__Issuer` và `Jwt__Audience`.

Mặc định, ứng dụng lưu dữ liệu trong các file UTF-8 tại `App_Data` bên trong thư mục dự án. Có thể đổi thư mục bằng cấu hình `Data:Directory` hoặc biến môi trường `Data__Directory`. Các file `students.csv`, `courses.csv`, `instructors.csv` và `users.csv` được tạo khi khởi động lần đầu. File tài khoản chứa password hash; hãy bảo vệ thư mục dữ liệu và không đưa file này lên source control.

Trong môi trường Development, lần chạy đầu tự tạo tài khoản Admin `admin@gmail.com` với mật khẩu `123456`. Đây là thông tin mặc định chỉ dành cho phát triển/demo; hãy đăng nhập và đổi cấu hình `AdminSeed:Password` sang mật khẩu mạnh trước khi triển khai, hoặc cấu hình `AdminSeed:Email`/`AdminSeed:Password` riêng. Môi trường không phải Development bắt buộc cấu hình rõ thông tin Admin ban đầu và mật khẩu ít nhất 8 ký tự.

## Chức năng

- CRUD sinh viên, khóa học và giảng viên.
- Admin quản lý tài khoản Student/Teacher, hồ sơ sinh viên/giảng viên và khóa học.
- Admin có trang ghi danh để thêm sinh viên vào khóa học hoặc hủy ghi danh; giới hạn sức chứa được kiểm tra.
- Kiểm tra mã/email trùng, khóa học/giảng viên liên quan, sức chứa khóa học và ngăn xóa dữ liệu đang được sử dụng.
- Đăng ký và đăng nhập; mật khẩu được băm bằng ASP.NET Core PasswordHasher.
- JWT Bearer có thời hạn 60 phút; giao diện MVC sử dụng cookie đăng nhập.
- Mặc định mọi trang MVC yêu cầu đăng nhập và tự chuyển đến `/Account/Login`; chỉ trang đăng nhập/đăng ký và tài nguyên tĩnh được công khai. Đăng nhập xong sẽ trở lại trang người dùng yêu cầu.
- Phân quyền: Admin quản lý dữ liệu/tài khoản và enrollment; Teacher xem sinh viên, giảng viên và khóa học được phân công; Student xem danh sách khóa học và hồ sơ được liên kết.
- Đăng ký công khai chỉ tạo tài khoản Student. Chỉ Admin có thể tạo tài khoản Teacher. `Course` là thực thể khóa học, không phải vai trò đăng nhập.

## Áp dụng SOLID

- **SRP:** Controller xử lý HTTP, Service chứa nghiệp vụ, Repository truy cập dữ liệu; ViewModel riêng cho dữ liệu giao diện.
- **OCP:** Có thể thay cách lưu trữ bằng Repository khác mà không đổi các service/controller.
- **LSP:** Các repository triển khai hợp đồng interface, có thể thay thế trong DI.
- **ISP:** Chia hợp đồng theo từng nhóm thực thể (`IStudentRepository`, `ICourseRepository`, `IInstructorRepository`).
- **DIP:** Controller và service phụ thuộc vào interface; `Program.cs` cấu hình các implementation bằng Dependency Injection.

## API xác thực

Các request POST nhận JSON. Ví dụ đăng ký chỉ có thể tạo vai trò Student:

```http
POST /api/auth/register
Content-Type: application/json

{"displayName":"Nguyen Van A","email":"a@example.com","password":"SecurePass123"}
```

Đăng nhập trả về `accessToken`, `tokenType` (`Bearer`), thời điểm hết hạn và thông tin vai trò:

```http
POST /api/auth/login
Content-Type: application/json

{"email":"a@example.com","password":"SecurePass123"}
```

Dùng token trong `Authorization: Bearer <accessToken>`:

- `GET /api/auth/me`: xem thông tin tài khoản hiện tại.
- `GET /api/admin/users`: liệt kê tài khoản (Admin).
- `POST /api/admin/users`: Admin tạo tài khoản với `role` là `Student` hoặc `Teacher`; có thể liên kết hồ sơ bằng `studentId` hoặc `instructorId`.
- `GET /api/admin/enrollments`: xem enrollment hiện tại (Admin).
- `POST /api/admin/enrollments`: Admin ghi danh hoặc hủy ghi danh bằng `{"studentId":1,"courseId":2}`; đặt `courseId` thành `null` để hủy.

Ví dụ payload tạo Teacher: `{"displayName":"Teacher One","email":"teacher@example.com","password":"SecurePass123","role":"Teacher","instructorId":1}`.

## Lưu trữ CSV

Mỗi file CSV có header cố định, giá trị được quote và escape theo quy tắc CSV; hỗ trợ dấu phẩy, dấu nháy và ký tự xuống dòng trong trường văn bản. Thay đổi được ghi vào file tạm trong cùng thư mục rồi thay thế file đích để giảm nguy cơ file bị ghi dở. Nếu file bị lỗi header hoặc dữ liệu, ứng dụng dừng với lỗi rõ ràng thay vì tự ghi đè dữ liệu.

CSV phù hợp cho ứng dụng mẫu hoặc một tiến trình ghi dữ liệu. Nó không cung cấp transaction hoặc khóa ghi dùng chung giữa nhiều instance; hãy dùng kho lưu trữ phù hợp nếu triển khai nhiều instance đồng thời.

## Cấu trúc chính

```text
Controllers/   Xử lý yêu cầu MVC
Data/          Đọc và ghi các file CSV
Models/        Thực thể nghiệp vụ
Repositories/  Truy cập dữ liệu qua interface
Services/      Quy tắc nghiệp vụ qua interface
ViewModels/    Dữ liệu đầu vào/hiển thị cho giao diện
Views/         Giao diện Razor
```

## Automated testing

Thư mục `StudentManagerment.Tests` chứa integration test bằng xUnit và
`WebApplicationFactory`. Test sử dụng thư mục CSV tạm và cấu hình JWT/admin
riêng, không ghi đè dữ liệu trong `App_Data`.

Chạy toàn bộ test suite:

```powershell
dotnet test .\StudentManagerment.Tests\StudentManagerment.Tests.csproj
```
