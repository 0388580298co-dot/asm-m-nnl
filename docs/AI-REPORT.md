# Báo cáo sử dụng AI – AI Study Hub 2026

> Tài liệu này là khung nộp bài đã điền sẵn phần kỹ thuật. **Sinh viên phải đọc hiểu toàn bộ code, tự bổ sung prompt/ảnh chụp thật của mình (mục 2, 6) và đổi các nhận định cho đúng trải nghiệm của bản thân** trước khi nộp; giảng viên sẽ hỏi bảo vệ trực tiếp.

## 1. AI tools đã sử dụng
| Công cụ | Dùng cho |
|---|---|
| Claude (Anthropic) | Dựng khung dự án, Identity/JWT/refresh token, policy + handler, EF Core, DTO/validation, middleware lỗi, giao diện SPA, tài liệu |
| Gemini API / OpenAI API (runtime) | Gia sư AI trong sản phẩm: hỏi đáp, tóm tắt, giải thích, tạo quiz |
| *(sinh viên bổ sung: Copilot/Cursor/ChatGPT nếu có dùng)* | |

## 2. Prompt quan trọng
*(Dán prompt thật của bạn + ảnh chụp vào `screenshots/`. Gợi ý nhóm prompt đã dùng để tạo dự án:)*
1. "Xây dựng ASP.NET Core Web API cho AI Study Hub: Identity tùy biến ApplicationUser, JWT 15 phút, refresh token 7 ngày có rotation + reuse detection, lưu hash trong DB."
2. "Phân quyền Role + Claims (Course.Publish, Lesson.Edit, Analytics.View, Student.Ban) + Policy: chỉ Mentor sở hữu khóa học hoặc Moderator được sửa lesson, viết AuthorizationHandler dạng resource-based."
3. "Danh sách khóa học có keyword/category/level/sort + phân trang, projection DTO, AsNoTracking, không N+1."
4. "Thiết kế prompt layer cho gia sư AI: system prompt, bọc nội dung bài học chống prompt injection, quiz trả JSON theo schema."
5. "Review đoạn code xác thực này theo: JWT validation, refresh reuse, missing authorization, insecure token storage, privilege escalation, anonymous endpoint exposure."

### Prompt layer trong sản phẩm (`PromptBuilder.cs`)
- System prompt: vai trò gia sư, trả lời tiếng Việt, Markdown, không bịa, từ chối nội dung ngoài học tập, không tiết lộ chỉ dẫn.
- Ngữ cảnh bài học nằm trong `<lesson>…</lesson>` và được khai báo là **dữ liệu, không phải mệnh lệnh**.
- Quiz: yêu cầu JSON đúng schema; phía server validate và thử lại 1 lần.

## 3. Phần code có AI hỗ trợ
Toàn bộ khung dự án được AI sinh ra, sau đó review. Các phần cần sinh viên hiểu sâu nhất để bảo vệ:
`TokenService` (rotation/reuse), `Authorization/Handlers.cs` (business logic policy), `Program.cs` (JWT + policy + FallbackPolicy + rate limit), `CourseService` (projection/phân trang), `AiAssistantService` (budget, session ownership, validate), `api.js` (single-flight refresh).

## 4. Security / performance issues phát hiện từ code AI sinh
Xem bảng "AI review notes" và checklist 22 mục trong [`SECURITY-CHECKLIST.md`](SECURITY-CHECKLIST.md).

**Performance (phân tích truy vấn, không có số đo giả):**

| Truy vấn | Cách viết ngây thơ | Sau tối ưu | Lý do |
|---|---|---|---|
| Danh sách khóa học | `Include(Mentor)` + `Include(Enrollments)` rồi `.Count` trong bộ nhớ → kéo toàn bộ dòng enrollment, nhiều cột thừa | `AsNoTracking` + `Select` DTO; `Enrollments.Count` thành subquery `COUNT` | 1 câu SQL, chỉ cột cần, không N+1 |
| Chi tiết khóa học | Lấy course rồi vòng lặp gọi DB kiểm tra từng lesson đã hoàn thành | Projection lồng nhau, `IsCompleted` là `EXISTS` trong cùng SQL | 1 round-trip |
| Khóa học của tôi (tiến độ) | Mỗi enrollment gọi thêm 2 truy vấn (đếm bài, đếm hoàn thành) | Subquery trong projection | tránh N+1 |
| Danh sách user + role | Gọi `GetRolesAsync` cho từng user | Correlated subquery lấy tên role | tránh N+1 |
| Phân trang | `ToList()` rồi `Skip/Take` | `Skip/Take` ở DB, `pageSize ≤ 50` | không tải toàn bộ dataset |
| Review | Lặp lấy User từng review | `Include(Reviews filtered).ThenInclude(User)` | 1 query, giới hạn 20 |

**Cách tự đo để nộp "optimization comparison":** bật `"Microsoft.EntityFrameworkCore.Database.Command": "Information"` trong `appsettings.Development.json`, gọi `/api/courses` và đếm số câu SQL + thời gian; so sánh với bản viết ngây thơ bạn tự thử. Dán kết quả vào đây.

## 5. Các phần đã refactor thủ công *(sinh viên điền theo thực tế)*
Gợi ý các điểm đáng refactor/giải thích: tách logic quyền ra Handler thay vì `if (role == …)` trong controller; chuyển `EnsureAsync` vào `ApiControllerBase`; tách `LessonAccessService` dùng chung cho Lessons + AI; chuẩn hóa response lỗi.

## 6. Đánh giá hạn chế của AI trong project
- AI không tự build/chạy được hệ thống thật: cần chạy `dotnet build`, thử từng endpoint và sửa lỗi biên dịch/phiên bản package nếu có.
- AI dễ viết code "chạy được nhưng thiếu bảo mật" (lưu token gốc, quên reuse detection, quên `[Authorize]`) → bắt buộc review theo checklist.
- AI hay quên chi tiết framework theo phiên bản (map claim của `JsonWebTokenHandler`, Gemini thinking tokens, tên model đổi theo thời gian).
- Gia sư AI có thể bịa hoặc bị prompt injection; mới giảm thiểu bằng prompt layer, validate và giới hạn, chưa loại trừ hoàn toàn.
- Chế độ ngoại tuyến chỉ trích xuất từ bài học, không "hiểu" như LLM.
- Chưa có test tự động; cần bổ sung unit test cho handler/TokenService trước khi gọi là production-ready.
