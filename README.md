# AI Study Hub 2026

Nền tảng học tập tích hợp AI: **ASP.NET Core 8 Web API + EF Core + SQL Server + Identity/JWT**, giao diện web thuần HTML/CSS/JS (không cần build) được phục vụ ngay từ API.

## Chạy nhanh (3 bước)

Yêu cầu: .NET 8 SDK, SQL Server hoặc LocalDB (đi kèm Visual Studio).

```bash
cd src/AiStudyHub.Api

# 1) Khóa ký JWT cho môi trường dev đã có sẵn trong appsettings.Development.json.
#    Khi triển khai thật, đặt khóa riêng:
#    dotnet user-secrets set "Jwt:Key" "<chuỗi ngẫu nhiên >= 32 ký tự>"

# 2) (Tuỳ chọn nhưng nên làm) bật AI thật - xem mục "Chat AI" bên dưới
dotnet user-secrets set "Ai:ApiKey" "<GEMINI_API_KEY>"

# 3) Chạy. DB tự được tạo + seed dữ liệu mẫu ở lần chạy đầu.
dotnet run
```

Mở <http://localhost:5080> (giao diện) hoặc <http://localhost:5080/swagger> (Swagger, có nút Authorize cho JWT).

Chuỗi kết nối nằm ở `appsettings.json` → `ConnectionStrings:Default` (mặc định LocalDB). Dùng SQL Server thường, ví dụ:
`Server=localhost;Database=AiStudyHub2026;User Id=sa;Password=...;TrustServerCertificate=True`.

### Tài khoản demo (mật khẩu `Study@2026`)

| Vai trò | Email |
|---|---|
| Admin | admin@studyhub.vn |
| Moderator | moderator@studyhub.vn |
| Mentor | mentor@studyhub.vn, mentor2@studyhub.vn |
| Student | student@studyhub.vn, student2@studyhub.vn |

> Chỉ dùng cho demo. Đặt `Database:Seed=false` và đổi mật khẩu khi triển khai thật.

## Chat AI hoạt động thế nào

Gia sư AI có 4 khả năng: **hỏi đáp theo bài học**, **tóm tắt**, **giải thích khái niệm**, **tạo quiz tương tác**. Lịch sử chat được lưu theo từng người dùng.

| Chế độ | Khi nào | Ghi chú |
|---|---|---|
| **Gemini** (mặc định) | `Ai:ApiKey` hoặc biến môi trường `GEMINI_API_KEY` có giá trị | Lấy key miễn phí tại Google AI Studio. Model mặc định `gemini-2.5-flash`, đổi ở `Ai:Model` nếu Google đổi tên model. |
| **OpenAI / tương thích OpenAI** | `Ai:Provider = "OpenAI"` + key (`OPENAI_API_KEY`) | Đặt `Ai:Model` (vd `gpt-4o-mini`), `Ai:BaseUrl` cho Groq/OpenRouter… |
| **Ngoại tuyến** | Không có API key | Gia sư trích xuất từ nội dung bài học (tóm tắt/hỏi đáp/quiz điền từ). Chất lượng thấp hơn LLM và được gắn nhãn rõ trên giao diện. |

Các lớp bảo vệ: prompt layer tách riêng (`Services/Ai/PromptBuilder.cs`), nội dung bài học bọc trong thẻ và coi là dữ liệu (giảm prompt injection), giới hạn độ dài input, giới hạn token đầu ra, **hạn mức token/ngày/người dùng**, rate limit 20 request/phút, timeout, validate phản hồi (không rỗng; quiz phải đúng schema 4 lựa chọn + đáp án hợp lệ, thử lại 1 lần), và **ghi log sử dụng AI** vào bảng `AiUsageLogs` (hiển thị cho Admin ở tab Thống kê).

## Kiến trúc

```
src/AiStudyHub.Api
├─ Domain/          Entity (ApplicationUser : IdentityUser, Course, Lesson, ...)
├─ Data/            AppDbContext (quan hệ, index), DbSeeder
├─ Dtos/            DTO + validation (không trả entity ra ngoài)
├─ Services/        TokenService, AuthService, CourseService, LessonAccessService, Ai/*
├─ Authorization/   AuthorizationHandler: LessonEdit, CourseOwner, BanTarget
├─ Controllers/     Auth, Courses, Lessons, Users, Analytics, Ai, Categories
├─ Common/          ExceptionMiddleware, AppException, Roles/Permissions/Policies
└─ wwwroot/         SPA (index.html, css, js: api.js, ui.js, chat.js, pages.js, app.js)
```

### Xác thực & phân quyền (Giai đoạn 1)
- **Identity** tùy biến `ApplicationUser` (FullName, AvatarUrl, Bio, LearningGoal, CreatedAt, IsActive).
- **JWT** access token 15 phút; **refresh token** 7 ngày, lưu DB dạng **hash SHA-256**, **xoay vòng** mỗi lần refresh, **phát hiện dùng lại** (token đã thu hồi bị dùng → thu hồi toàn bộ phiên). Logout thu hồi token. Frontend giữ access token trong bộ nhớ, refresh token trong **cookie HttpOnly + SameSite=Strict** → tự đăng nhập lại khi mở lại trang.
- **Role**: Admin / Moderator / Mentor / Student. Đăng ký công khai luôn là Student (DTO không có trường role).
- **Claims** (`permission`): `Course.Publish`, `Lesson.Edit`, `Analytics.View`, `Student.Ban` – gán theo role, đóng vào JWT.
- **Policy** + `AuthorizationHandler`: sửa lesson = (Mentor **sở hữu** khóa học) hoặc Moderator (hoặc Admin); ban user có quy tắc riêng (không ban Admin/chính mình, Moderator chỉ ban Student). Có `FallbackPolicy` yêu cầu đăng nhập cho mọi endpoint – endpoint công khai phải `[AllowAnonymous]` tường minh.
- Tài khoản bị ban bị chặn **ngay lập tức** (kiểm tra `IsActive` mỗi request) và mất refresh token.

### API & dữ liệu (Giai đoạn 2)
RESTful, DTO tách entity, validation (Title bắt buộc, Price > 0, Level ∈ Beginner/Intermediate/Advanced), middleware lỗi toàn cục trả `{ message, statusCode, timestamp }`, tìm kiếm/lọc/sắp xếp/phân trang (`/api/courses?keyword=ai&level=beginner&categoryId=1&sort=rating|newest|popular&page=1&pageSize=9`, pageSize ≤ 50). Truy vấn danh sách dùng `AsNoTracking` + `Select` projection (không N+1); chi tiết khóa học là **một** câu SQL; `Include/ThenInclude` có lọc dùng cho review.

### Endpoint chính

| Nhóm | Endpoint |
|---|---|
| Auth | `POST /api/auth/register · login · logout · refresh-token`, `GET/PUT /api/auth/me`, `POST /api/auth/change-password` |
| Courses | `GET/POST /api/courses`, `GET/PUT/DELETE /api/courses/{id}`, `GET /api/courses/mine`, `POST /api/courses/{id}/publish · unpublish · enroll`, `GET/POST /api/courses/{id}/reviews` |
| Lessons | `GET/PUT/DELETE /api/lessons/{id}`, `POST /api/courses/{id}/lessons`, `POST /api/lessons/{id}/complete`, `GET /api/enrollments/mine` |
| Users (admin) | `GET /api/users`, `POST /api/users/{id}/ban · unban`, `PUT /api/users/{id}/role` |
| Analytics | `GET /api/analytics/overview` |
| AI | `POST /api/ai/chat · quiz`, `GET /api/ai/status · sessions`, `GET/DELETE /api/ai/sessions/{id}` |

File `src/AiStudyHub.Api/api.http` có sẵn các request mẫu (REST Client / Rider / VS).

## Chức năng thêm so với đề
Dashboard theo vai trò, theo dõi tiến độ bài học, đánh giá khóa học, Studio cho mentor (tạo khóa học/bài học, xuất bản), trang quản trị (người dùng, khóa học, thống kê + biểu đồ), lịch sử chat AI, giao diện sáng/tối, responsive, hạn mức & thống kê AI.

## Lưu ý & hạn chế đã biết
- DB tạo bằng `EnsureCreated` để chạy ngay. Muốn dùng migration: `dotnet ef migrations add Init` rồi thay `EnsureCreatedAsync` bằng `MigrateAsync` trong `DbSeeder`.
- Role/claim trong access token chỉ cập nhật ở lần refresh kế tiếp (tối đa 15 phút); đổi role/ban sẽ thu hồi refresh token, riêng ban có hiệu lực ngay.
- Mở nhiều tab cùng lúc có thể refresh đồng thời với cùng một token và bị buộc đăng nhập lại (đánh đổi của reuse detection).
- Tài liệu nộp bài nằm trong `docs/`.
