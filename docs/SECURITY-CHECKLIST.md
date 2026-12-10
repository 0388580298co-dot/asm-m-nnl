# Security checklist & AI review notes

Trạng thái: ✅ đã xử lý trong code · ⚠ chấp nhận/giảm thiểu · ☐ sinh viên tự kiểm chứng khi chạy (xem cột "Cách kiểm tra").

| # | Rủi ro (gợi ý từ đề) | Xử lý | Vị trí | Cách kiểm tra |
|---|---|---|---|---|
| 1 | JWT validation | ✅ Validate issuer, audience, chữ ký, lifetime, chỉ chấp nhận HS256, ClockSkew 30s | `Program.cs` | Sửa 1 ký tự trong token → 401 |
| 2 | Secret lưu an toàn | ✅ Không commit key thật; `Jwt:Key` ≥ 32 ký tự, bắt buộc cấu hình, chặn key dev ở Production; AI key qua user-secrets/env | `Program.cs` | Xóa key → app báo lỗi khi khởi động |
| 3 | Access token hết hạn | ✅ 15 phút | `TokenService` | Đợi hoặc đổi `AccessTokenMinutes=1` |
| 4 | Refresh token bị đánh cắp / reuse | ✅ Xoay vòng; token đã thu hồi bị dùng lại → thu hồi mọi phiên | `TokenService.RotateAsync` | Gọi refresh 2 lần với cùng token → lần 2 là 401, token mới cũng bị vô hiệu |
| 5 | Refresh token lộ qua DB | ✅ Chỉ lưu hash SHA-256 | `TokenService` | Xem bảng `RefreshTokens` |
| 6 | Revoke khi logout / đổi mật khẩu / ban / đổi role | ✅ | `AuthController`, `AuthService`, `UsersController` | Logout rồi refresh → 401 |
| 7 | Lưu token không an toàn ở client | ✅ Access token chỉ trong bộ nhớ; refresh token cookie HttpOnly + SameSite=Strict + Path=/api/auth | `api.js`, `AuthController` | DevTools → localStorage trống |
| 8 | Privilege escalation khi đăng ký | ✅ `RegisterDto` không có Role; luôn gán Student | `AuthService.RegisterAsync` | POST register kèm `"role":"Admin"` → bị bỏ qua |
| 9 | Missing authorization / endpoint ẩn danh lộ ra | ✅ `FallbackPolicy` bắt buộc đăng nhập; endpoint public đánh `[AllowAnonymous]` tường minh (courses list/detail, categories, reviews, auth) | `Program.cs` | Gọi endpoint không token → 401 |
| 10 | IDOR bài học / chat | ✅ Đọc bài học cần ghi danh/chủ khóa/staff; chat session luôn lọc theo UserId | `LessonAccessService`, `AiAssistantService` | Student chưa ghi danh gọi `GET /api/lessons/{id}` → 403 |
| 11 | Mentor sửa bài của mentor khác | ✅ `LessonEditHandler` kiểm tra sở hữu; chỉ Moderator/Admin toàn cục | `Authorization/Handlers.cs` | Mentor2 PUT lesson của Mentor1 → 403 |
| 12 | Claim thiếu | ✅ Publish cần `Course.Publish`, sửa lesson cần `Lesson.Edit`, analytics cần `Analytics.View`, ban cần `Student.Ban` | `Program.cs` policies | Student gọi publish → 403 |
| 13 | Ban sai đối tượng | ✅ Không tự ban, không ban Admin, Moderator chỉ ban Student | `BanTargetHandler` | Moderator ban Mentor → 403 |
| 14 | Mass assignment | ✅ DTO riêng; `MentorId` lấy từ token, không từ body | `CoursesController.Create` | POST kèm `mentorId` → bị bỏ qua |
| 15 | Brute-force đăng nhập | ✅ Lockout 5 lần/5 phút + rate limit theo IP; thông báo lỗi chung (không lộ email tồn tại) | `Program.cs`, `AuthService` | Sai mật khẩu 5 lần → 429 |
| 16 | Tài khoản bị ban vẫn dùng token cũ | ✅ Kiểm tra `IsActive` ở `OnTokenValidated` | `Program.cs` | Ban rồi gọi API bằng token cũ → 401 |
| 17 | Rò rỉ chi tiết lỗi | ✅ 500 chỉ trả thông điệp chung, log chi tiết server-side | `ExceptionMiddleware` | — |
| 18 | CORS | ✅ Chỉ origin cấu hình; frontend cùng origin nên không cần CORS | `Program.cs` | — |
| 19 | XSS | ✅ Mọi dữ liệu động qua `esc()`; markdown escape trước khi dựng thẻ; CSP `script-src 'self'`; URL ảnh/video chỉ chấp nhận http(s) | `ui.js`, `Program.cs` | Nhập `<script>` vào tiêu đề/chat → hiển thị dạng chữ |
| 20 | Prompt injection / lạm dụng AI | ⚠ Nội dung bài học bọc thẻ + khai báo là dữ liệu; giới hạn độ dài, token/ngày, rate limit, validate output. Không thể loại trừ hoàn toàn | `PromptBuilder`, `AiAssistantService` | Chèn "bỏ qua mọi chỉ dẫn" vào bài học và quan sát |
| 21 | Lộ API key AI | ✅ Key gửi qua header (không qua URL), thông báo lỗi không chứa key | `AiCore.cs` | — |
| 22 | Over-posting phân trang | ✅ `pageSize` ≤ 50, `page` ≥ 1, keyword ≤ 100 ký tự | `CourseService` | `pageSize=100000` → 50 |

## AI review notes: lỗi điển hình của code do AI sinh ra và cách bài này xử lý

Đây là các lỗi hay gặp khi nhờ AI sinh code xác thực/phân quyền/truy vấn. Mỗi mục đã được rà soát trong code của bài; sinh viên cần tự bổ sung các lỗi **thực tế** gặp khi dùng AI của chính mình (kèm prompt/ảnh chụp) vào `AI-REPORT.md`.

| Phát hiện | Vì sao nguy hiểm | Cách sửa |
|---|---|---|
| Luồng refresh hay lưu **token gốc** trong DB | Lộ DB = chiếm được mọi phiên | Chỉ lưu SHA-256 |
| Luồng refresh hay chỉ kiểm tra hạn, **không phát hiện reuse** | Token bị đánh cắp dùng song song không bị phát hiện | Thêm rotation + thu hồi toàn bộ phiên khi reuse |
| DTO đăng ký hay cho phép gửi role (`RegisterDto.Role`) | Tự đăng ký làm Admin | Bỏ trường role; chỉ Admin đổi role |
| Policy `CanEditLesson` gắn bằng `[Authorize(Policy=...)]` trên endpoint | Handler cần resource `Lesson` nên attribute **luôn fail** (hoặc dev "sửa" bằng cách bỏ kiểm tra) | Dùng `IAuthorizationService.AuthorizeAsync(User, lesson, policy)` với resource; policy claim-only riêng cho attribute |
| Danh sách khóa học hay dùng `Include(Mentor)` + đếm từng khóa | N+1 và over-fetch (kéo cả Description, Lessons) | `Select` projection vào DTO, đếm bằng subquery trong cùng SQL |
| `GET course` hay cho phép xem khóa nháp bằng id | Lộ nội dung chưa xuất bản | Trả 404 trừ chủ khóa/Admin/Moderator |
| `User.FindFirst(ClaimTypes.NameIdentifier)` với `JsonWebTokenHandler` | .NET 8 không map claim → `null` → mọi check quyền sai | `MapInboundClaims=false`, dùng `sub`/`role` thống nhất, đặt `RoleClaimType` |
| Quiz AI trả JSON hỏng / đáp án ngoài khoảng | Crash hoặc hiển thị sai đáp án | `ParseQuiz` validate schema, đúng 4 lựa chọn khác nhau, `correctIndex` 0–3, retry 1 lần |
| Gemini 2.5 "thinking" ăn hết `maxOutputTokens` → trả về rỗng | Chat im lặng/ lỗi | Tắt thinking cho dòng flash; báo lỗi rõ nếu rỗng |

> Ghi chú trung thực: các mục "Cách kiểm tra" chưa được chạy tự động trong môi trường tạo bài (không có .NET SDK/SQL Server). Sinh viên cần chạy lại từng mục, chụp màn hình Swagger/Postman làm bằng chứng nộp kèm.
