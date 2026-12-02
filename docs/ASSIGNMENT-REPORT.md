# Báo cáo Assignment — Kiểm thử nâng cao cùng AI (.NET)

## Thông tin sinh viên
- Họ và tên: [Điền họ tên]
- Lớp: [Điền lớp]
- Môn học: Kiểm thử nâng cao cùng AI (.NET)
- Repository: https://github.com/0388580298co-dot/asm-m-nnl

## Y1 — Thiết lập môi trường & test đầu tiên
Dự án NUnit trên .NET 8, cài Selenium WebDriver. Smoke test kiểm tra tiêu đề SauceDemo là "Swag Labs". Bổ sung ảnh build/test thực tế.

## Y2 — Tự động hóa Selenium
Tự động đăng nhập standard_user, xác nhận trang Products, thêm sản phẩm và mở giỏ hàng. Bổ sung ảnh thực tế.

## Y3 — Chờ tường minh
BasePage dùng WebDriverWait, không dùng Thread.Sleep. Chạy 3 lần liên tiếp và điền kết quả/ảnh.

## Y4 — OOP & Page Object Model
BasePage cung cấp thao tác phần tử có chờ. LoginPage, InventoryPage và CartPage giữ locator private. Mô tả ví dụ đổi locator chỉ sửa tại Page Object.

## Y5 — Cấu hình & Data-Driven
appsettings.json lưu URL, trình duyệt, timeout và headless. login-cases.json được nạp bằng TestCaseSource. Hiện có 3 ca dữ liệu.

## Y6 — Runner, báo cáo, logging & song song
Có log tiến trình, ảnh khi test lỗi và xuất TRX. Fixture được cấu hình chạy song song. Chạy đo tuần tự/song song và điền số liệu thực tế.

## Y7 — AI có kiểm soát
Xem docs/AI-REVIEW.md. Đính kèm prompt, bảng GIỮ/BỎ/SỬA, checklist 6 điểm và bằng chứng một câu trả lời AI sai thực tế.

## Y8 — Git nâng cao
- Nhánh tính năng: [Điền tên nhánh]
- Pull Request đã merge: [Điền URL]
- Xung đột và cách xử lý: [Mô tả tình huống thực tế]

## Y9 — CI/CD GitHub Actions
Workflow .github/workflows/tests.yml chạy khi push và pull request vào main, dùng Chrome headless. Bổ sung URL/ảnh trạng thái CI gần nhất.

## Y10 — README & GitHub profile
README hướng dẫn cài đặt, chạy test và mô tả cấu trúc. Hoàn thiện ghim repository, mô tả và profile; bổ sung ảnh.

## Kết luận
[Đánh giá kết quả thực tế, hạn chế và hướng cải thiện.]