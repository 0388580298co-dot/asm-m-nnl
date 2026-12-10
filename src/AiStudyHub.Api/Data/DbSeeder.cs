using AiStudyHub.Api.Common;
using AiStudyHub.Api.Domain;
using AiStudyHub.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AiStudyHub.Api.Data;

/// <summary>Tạo DB (EnsureCreated), role, tài khoản demo và dữ liệu mẫu có nội dung thật để thử AI.</summary>
public static class DbSeeder
{
    public static async Task InitializeAsync(IServiceProvider sp, bool seed, string defaultPassword)
    {
        var db = sp.GetRequiredService<AppDbContext>();
        var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger("DbSeeder");
        await db.Database.EnsureCreatedAsync();

        var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var r in Roles.All)
            if (!await roleManager.RoleExistsAsync(r)) await roleManager.CreateAsync(new IdentityRole(r));

        if (!seed || await db.Users.AnyAsync()) return;

        var users = sp.GetRequiredService<UserManager<ApplicationUser>>();
        async Task<ApplicationUser> Make(string email, string name, string role, string? goal = null, string? bio = null)
        {
            var u = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, FullName = name, LearningGoal = goal, Bio = bio };
            (await users.CreateAsync(u, defaultPassword)).ThrowIfFailed();
            (await users.AddToRoleAsync(u, role)).ThrowIfFailed();
            await PermissionSync.SyncAsync(users, u, role);
            return u;
        }

        await Make("admin@studyhub.vn", "Quản trị viên", Roles.Admin);
        await Make("moderator@studyhub.vn", "Trần Thu Hà", Roles.Moderator);
        var mentor1 = await Make("mentor@studyhub.vn", "Nguyễn Minh Khoa", Roles.Mentor, bio: "Kỹ sư AI/Backend 8 năm kinh nghiệm, từng làm việc tại các startup công nghệ.");
        var mentor2 = await Make("mentor2@studyhub.vn", "Lê Phương Anh", Roles.Mentor, bio: "Full-stack developer, chuyên Vue.js và bảo mật ứng dụng web.");
        var student = await Make("student@studyhub.vn", "Phạm Gia Bảo", Roles.Student, goal: "Trở thành lập trình viên backend .NET trong 12 tháng.");
        var student2 = await Make("student2@studyhub.vn", "Võ Thanh Mai", Roles.Student, goal: "Hiểu AI để ứng dụng vào công việc marketing.");

        var cats = new[] { "Trí tuệ nhân tạo", "Backend", "Frontend", "Bảo mật" }.Select(n => new Category { Name = n }).ToList();
        db.Categories.AddRange(cats);
        await db.SaveChangesAsync();
        Category C(string n) => cats.First(c => c.Name == n);

        Course MakeCourse(string title, string desc, decimal price, CourseLevel lvl, string cat, ApplicationUser m, bool pub, int daysAgo, params Lesson[] lessons)
        {
            var c = new Course { Title = title, Description = desc, Price = price, Level = lvl, CategoryId = C(cat).Id, MentorId = m.Id, IsPublished = pub, CreatedAt = DateTime.UtcNow.AddDays(-daysAgo) };
            var i = 1;
            foreach (var l in lessons) { l.Order = i++; c.Lessons.Add(l); }
            return c;
        }
        Lesson L(string t, int min, string content) => new() { Title = t, DurationMinutes = min, Content = content };

        var courses = new List<Course>
        {
            MakeCourse("Nhập môn Trí tuệ nhân tạo và Machine Learning",
                "Hiểu AI, Machine Learning và Deep Learning từ con số 0 qua ví dụ thực tế, không cần nền tảng toán nặng.",
                199000, CourseLevel.Beginner, "Trí tuệ nhân tạo", mentor1, true, 40,
                L("AI là gì? Bức tranh tổng quan", 12,
                  "Trí tuệ nhân tạo (AI) là lĩnh vực khoa học máy tính nhằm tạo ra các hệ thống có thể thực hiện những công việc thường đòi hỏi trí thông minh của con người, chẳng hạn nhận dạng hình ảnh, hiểu ngôn ngữ và ra quyết định.\n\n" +
                  "Machine Learning (học máy) là một nhánh của AI, trong đó máy tính học quy luật từ dữ liệu thay vì được lập trình từng quy tắc cụ thể. Deep Learning (học sâu) là một nhánh của Machine Learning, sử dụng mạng nơ-ron nhiều tầng để học các đặc trưng phức tạp.\n\n" +
                  "Có ba kiểu học chính. Học có giám sát dùng dữ liệu đã gắn nhãn để dự đoán, ví dụ phân loại email spam. Học không giám sát tìm cấu trúc ẩn trong dữ liệu chưa gắn nhãn, ví dụ phân nhóm khách hàng. Học tăng cường cho phép tác tử học qua phần thưởng và hình phạt khi tương tác với môi trường.\n\n" +
                  "Một dự án AI thường đi qua các bước: xác định bài toán, thu thập dữ liệu, làm sạch dữ liệu, huấn luyện mô hình, đánh giá và triển khai. Chất lượng dữ liệu thường quyết định chất lượng mô hình nhiều hơn việc chọn thuật toán."),
                L("Hồi quy tuyến tính và phân loại", 15,
                  "Hồi quy tuyến tính dự đoán một giá trị số liên tục, ví dụ giá nhà theo diện tích. Mô hình tìm đường thẳng phù hợp nhất với dữ liệu bằng cách giảm thiểu sai số bình phương trung bình giữa giá trị dự đoán và giá trị thực.\n\n" +
                  "Phân loại dự đoán một nhãn rời rạc, ví dụ email là spam hay không phải spam. Hồi quy logistic là thuật toán phân loại cơ bản, trả về xác suất thuộc một lớp và dùng ngưỡng để quyết định nhãn.\n\n" +
                  "Để đánh giá mô hình phân loại ta dùng độ chính xác, precision và recall. Precision cho biết trong số các dự đoán dương tính có bao nhiêu phần trăm đúng. Recall cho biết trong số các trường hợp dương tính thực tế mô hình bắt được bao nhiêu phần trăm.\n\n" +
                  "Quá khớp (overfitting) xảy ra khi mô hình ghi nhớ dữ liệu huấn luyện nhưng hoạt động kém trên dữ liệu mới. Cách giảm quá khớp gồm thêm dữ liệu, đơn giản hóa mô hình, dùng regularization và kiểm tra chéo."),
                L("Mạng nơ-ron và Deep Learning", 18,
                  "Mạng nơ-ron nhân tạo gồm các lớp nơ-ron: lớp đầu vào, một hoặc nhiều lớp ẩn và lớp đầu ra. Mỗi nơ-ron nhận các đầu vào, nhân với trọng số, cộng độ lệch rồi đưa qua hàm kích hoạt như ReLU hoặc sigmoid.\n\n" +
                  "Quá trình huấn luyện dùng lan truyền ngược (backpropagation) để tính độ dốc của hàm mất mát theo từng trọng số, sau đó thuật toán gradient descent cập nhật trọng số theo hướng làm giảm mất mát. Tốc độ học (learning rate) quyết định bước cập nhật lớn hay nhỏ.\n\n" +
                  "Mạng tích chập (CNN) rất hiệu quả với ảnh vì chia sẻ trọng số và phát hiện đặc trưng cục bộ như cạnh, góc. Mạng Transformer dùng cơ chế attention để xử lý chuỗi và là nền tảng của các mô hình ngôn ngữ lớn hiện nay.\n\n" +
                  "Deep Learning cần nhiều dữ liệu và sức mạnh tính toán, thường dùng GPU. Với dữ liệu nhỏ, các mô hình học máy truyền thống thường cho kết quả tốt hơn và dễ giải thích hơn.")),

            MakeCourse("Lập trình ASP.NET Core Web API từ cơ bản",
                "Xây dựng RESTful API chuẩn doanh nghiệp với ASP.NET Core, Entity Framework Core và SQL Server.",
                299000, CourseLevel.Intermediate, "Backend", mentor1, true, 30,
                L("RESTful API và Controller", 14,
                  "REST là phong cách kiến trúc dựa trên tài nguyên. Mỗi tài nguyên có một URL dạng danh từ, ví dụ /api/courses, và được thao tác bằng các phương thức HTTP chuẩn: GET để đọc, POST để tạo, PUT để cập nhật và DELETE để xóa.\n\n" +
                  "Mã trạng thái HTTP cần dùng đúng: 200 thành công, 201 đã tạo, 204 không có nội dung, 400 dữ liệu không hợp lệ, 401 chưa xác thực, 403 không đủ quyền, 404 không tìm thấy và 500 lỗi máy chủ.\n\n" +
                  "Trong ASP.NET Core, controller kế thừa ControllerBase và được gắn thuộc tính ApiController để tự động kiểm tra model và trả về lỗi 400. Không trả entity trực tiếp; hãy dùng DTO để kiểm soát dữ liệu và tránh lộ thông tin nhạy cảm."),
                L("Entity Framework Core và tối ưu truy vấn", 18,
                  "Entity Framework Core là ORM giúp ánh xạ bảng cơ sở dữ liệu thành lớp C#. Quan hệ một-nhiều được cấu hình bằng khóa ngoại và thuộc tính điều hướng.\n\n" +
                  "Vấn đề N+1 xảy ra khi chạy một truy vấn lấy danh sách rồi chạy thêm một truy vấn cho từng phần tử để lấy dữ liệu liên quan. Cách khắc phục là dùng Include và ThenInclude để nạp dữ liệu liên quan trong cùng truy vấn, hoặc tốt hơn là dùng Select projection vào DTO để chỉ lấy các cột cần thiết.\n\n" +
                  "AsNoTracking nên dùng cho truy vấn chỉ đọc vì EF Core không cần theo dõi thay đổi, giúp giảm bộ nhớ và tăng tốc. Phân trang phải thực hiện ở cơ sở dữ liệu bằng Skip và Take, đồng thời giới hạn pageSize tối đa để tránh tải toàn bộ dữ liệu."),
                L("Middleware và xử lý lỗi toàn cục", 12,
                  "Middleware là các thành phần nối tiếp nhau trong pipeline xử lý request. Mỗi middleware có thể xử lý request, gọi middleware tiếp theo và xử lý response trên đường quay về. Thứ tự đăng ký middleware rất quan trọng.\n\n" +
                  "Middleware xử lý lỗi toàn cục bọc toàn bộ phần phía sau trong khối try-catch, ghi log lỗi và trả về một định dạng JSON thống nhất gồm message, statusCode và timestamp. Với lỗi 500 không nên trả chi tiết ngoại lệ cho client vì có thể làm lộ thông tin nội bộ.\n\n" +
                  "Nên đặt middleware xử lý lỗi ở đầu pipeline để nó bắt được ngoại lệ phát sinh từ tất cả middleware và controller phía sau.")),

            MakeCourse("Prompt Engineering thực chiến",
                "Viết prompt hiệu quả cho ChatGPT, Gemini và Claude: cấu trúc, ví dụ mẫu, kiểm chứng và an toàn.",
                149000, CourseLevel.Beginner, "Trí tuệ nhân tạo", mentor1, true, 20,
                L("Nguyên tắc viết prompt hiệu quả", 10,
                  "Một prompt tốt cần rõ vai trò, nhiệm vụ, ngữ cảnh, định dạng đầu ra và ràng buộc. Ví dụ: hãy đóng vai gia sư toán, giải thích khái niệm đạo hàm cho học sinh lớp 11 bằng ba ý ngắn kèm một ví dụ.\n\n" +
                  "Few-shot prompting là cung cấp vài ví dụ đầu vào và đầu ra mong muốn để mô hình bắt chước cách làm. Chain-of-thought khuyến khích mô hình suy luận từng bước trước khi đưa ra đáp án, giúp cải thiện các bài toán nhiều bước.\n\n" +
                  "Hãy lặp lại và cải tiến prompt: kiểm tra kết quả, thêm ràng buộc khi mô hình lạc đề và nêu rõ điều không được làm. Luôn kiểm chứng thông tin quan trọng vì mô hình có thể trả lời sai một cách rất tự tin."),
                L("Rủi ro: ảo giác và prompt injection", 12,
                  "Ảo giác (hallucination) là hiện tượng mô hình sinh ra thông tin nghe hợp lý nhưng sai sự thật. Để giảm ảo giác, hãy cung cấp tài liệu nguồn, yêu cầu mô hình chỉ trả lời dựa trên tài liệu và cho phép nó nói không biết.\n\n" +
                  "Prompt injection là tấn công trong đó nội dung không đáng tin, ví dụ văn bản người dùng tải lên, chứa chỉ dẫn nhằm điều khiển mô hình làm sai ý định ban đầu. Biện pháp phòng ngừa gồm tách rõ chỉ dẫn hệ thống với dữ liệu, coi dữ liệu ngoài là không đáng tin, giới hạn quyền của mô hình và kiểm tra đầu ra.\n\n" +
                  "Không bao giờ đưa khóa API, mật khẩu hoặc dữ liệu cá nhân nhạy cảm vào prompt gửi tới dịch vụ bên thứ ba nếu không có sự cho phép phù hợp.")),

            MakeCourse("Xây dựng giao diện với Vue.js 3",
                "Nắm vững Composition API, routing và gọi API bằng Axios để dựng ứng dụng web hiện đại.",
                249000, CourseLevel.Beginner, "Frontend", mentor2, true, 12,
                L("Reactivity và Composition API", 14,
                  "Vue 3 dùng hệ thống phản ứng (reactivity) để tự động cập nhật giao diện khi dữ liệu thay đổi. Hàm ref bọc một giá trị nguyên thủy thành đối tượng phản ứng truy cập qua thuộc tính value, còn reactive biến một đối tượng thành phản ứng.\n\n" +
                  "Computed tạo giá trị dẫn xuất được lưu đệm và chỉ tính lại khi phụ thuộc thay đổi. Watch cho phép chạy hiệu ứng phụ khi một nguồn dữ liệu thay đổi, ví dụ gọi API khi từ khóa tìm kiếm đổi.\n\n" +
                  "Composition API gom logic liên quan vào các hàm composable có thể tái sử dụng giữa nhiều component, giúp mã dễ bảo trì hơn so với Options API khi component lớn dần."),
                L("Gọi API và quản lý token với Axios", 12,
                  "Axios là thư viện HTTP phổ biến. Interceptor của request cho phép gắn tiêu đề Authorization dạng Bearer cùng access token vào mọi yêu cầu. Interceptor của response bắt lỗi 401 để làm mới token hoặc chuyển người dùng về trang đăng nhập.\n\n" +
                  "Nên lưu access token trong bộ nhớ và giữ refresh token trong cookie HttpOnly để mã JavaScript, kể cả khi bị tấn công XSS, không đọc được refresh token. Khi làm mới token, chỉ gửi một yêu cầu làm mới duy nhất và cho các yêu cầu khác chờ kết quả.\n\n" +
                  "Với lỗi 403, hiển thị thông báo không đủ quyền thay vì chuyển hướng đăng nhập, vì người dùng đã xác thực nhưng không được phép thực hiện thao tác.")),

            MakeCourse("Bảo mật ứng dụng web với JWT và ASP.NET Core Identity",
                "Thiết kế xác thực và phân quyền chuẩn production: JWT, refresh token rotation, role, claim và policy.",
                399000, CourseLevel.Advanced, "Bảo mật", mentor2, true, 6,
                L("JWT và Refresh Token", 16,
                  "JWT gồm ba phần là header, payload và chữ ký. Máy chủ ký token bằng khóa bí mật nên người dùng không thể sửa payload mà không bị phát hiện. Payload chỉ được mã hóa base64 chứ không được bảo mật, vì vậy không đặt dữ liệu nhạy cảm vào token.\n\n" +
                  "Access token nên sống ngắn, ví dụ 15 phút, để giảm thiệt hại khi bị lộ. Refresh token sống lâu hơn, ví dụ 7 ngày, được lưu trong cơ sở dữ liệu dưới dạng băm để dùng cấp access token mới.\n\n" +
                  "Refresh token rotation nghĩa là mỗi lần làm mới, token cũ bị thu hồi và token mới được cấp. Nếu một token đã thu hồi bị dùng lại, hệ thống coi đó là dấu hiệu bị đánh cắp và thu hồi toàn bộ token của người dùng."),
                L("Role, Claim và Policy", 16,
                  "Phân quyền theo role gom người dùng vào nhóm như Admin, Mentor hay Student. Phân quyền theo claim chi tiết hơn: mỗi claim như Course.Publish đại diện cho một quyền cụ thể và được kiểm tra trước khi cho phép thao tác.\n\n" +
                  "Policy-based authorization cho phép biểu diễn quy tắc nghiệp vụ phức tạp bằng các requirement và handler. Ví dụ, chỉ được sửa bài học nếu là Mentor sở hữu khóa học chứa bài học đó hoặc là Moderator. Handler nhận resource là bài học để kiểm tra quyền sở hữu.\n\n" +
                  "Cần chú ý các rủi ro như IDOR khi kiểm tra quyền chỉ dựa trên id trong URL, leo thang đặc quyền khi API cho phép client tự chọn role lúc đăng ký, và endpoint quên gắn thuộc tính phân quyền. Nên đặt chính sách mặc định yêu cầu đăng nhập cho mọi endpoint."),
                L("Lưu trữ token an toàn phía client", 10,
                  "Lưu token trong localStorage tiện lợi nhưng mọi mã JavaScript chạy trên trang, bao gồm mã độc từ tấn công XSS, đều đọc được. Cookie HttpOnly không thể đọc bằng JavaScript nên phù hợp để lưu refresh token.\n\n" +
                  "Cookie cần thuộc tính SameSite để giảm nguy cơ CSRF và thuộc tính Secure để chỉ gửi qua HTTPS. Giới hạn đường dẫn cookie chỉ cho các endpoint xác thực để giảm bề mặt tấn công.\n\n" +
                  "Ngoài ra nên cấu hình Content-Security-Policy, kiểm soát CORS chỉ cho các nguồn tin cậy và giới hạn tốc độ đăng nhập để chống dò mật khẩu."))
        };

        courses.Add(MakeCourse("Kiến trúc Microservices (bản nháp)", "Khóa học đang soạn, chưa xuất bản.", 499000, CourseLevel.Advanced, "Backend", mentor1, false, 1,
            L("Giới thiệu Microservices", 10, "Microservices chia hệ thống thành các dịch vụ nhỏ, triển khai độc lập, giao tiếp qua API hoặc hàng đợi thông điệp.")));

        db.Courses.AddRange(courses);
        await db.SaveChangesAsync();

        // Ghi danh + tiến độ + đánh giá mẫu
        var c1 = courses[0]; var c2 = courses[1]; var c3 = courses[2];
        db.Enrollments.AddRange(
            new Enrollment { UserId = student.Id, CourseId = c1.Id, EnrolledAt = DateTime.UtcNow.AddDays(-5) },
            new Enrollment { UserId = student.Id, CourseId = c2.Id, EnrolledAt = DateTime.UtcNow.AddDays(-2) },
            new Enrollment { UserId = student2.Id, CourseId = c1.Id, EnrolledAt = DateTime.UtcNow.AddDays(-3) },
            new Enrollment { UserId = student2.Id, CourseId = c3.Id, EnrolledAt = DateTime.UtcNow.AddDays(-1) });
        db.LessonProgresses.AddRange(
            new LessonProgress { UserId = student.Id, LessonId = c1.Lessons.First().Id },
            new LessonProgress { UserId = student.Id, LessonId = c2.Lessons.First().Id });

        var rv = new[]
        {
            (c1, student, 5, "Giải thích rất dễ hiểu, ví dụ gần gũi."),
            (c1, student2, 4, "Nội dung chắc, mong có thêm bài thực hành."),
            (c3, student2, 5, "Học xong viết prompt hiệu quả hơn hẳn.")
        };
        foreach (var (c, u, stars, cmt) in rv)
            db.Reviews.Add(new Review { CourseId = c.Id, UserId = u.Id, Stars = stars, Comment = cmt });
        await db.SaveChangesAsync();

        foreach (var g in db.Reviews.GroupBy(r => r.CourseId).Select(g => new { g.Key, Avg = g.Average(r => (double)r.Stars), N = g.Count() }).ToList())
            await db.Courses.Where(c => c.Id == g.Key).ExecuteUpdateAsync(s => s
                .SetProperty(c => c.RatingAverage, Math.Round(g.Avg, 2)).SetProperty(c => c.RatingCount, g.N));

        logger.LogWarning("Seeded demo data. Demo accounts use the default seed password - change it before any real deployment.");
    }
}
