# Báo cáo Assignment — Kiểm thử nâng cao cùng AI (.NET)

## Thông tin sinh viên
- Họ và tên: [Sinh viên tự điền]
- Mã sinh viên: [Sinh viên tự điền]
- Lớp: [Sinh viên tự điền]
- Môn học: Kiểm thử nâng cao cùng AI (.NET)
- Repository: https://github.com/0388580298co-dot/asm-m-nnl

## Phạm vi và môi trường
- Website kiểm thử: https://www.saucedemo.com/
- Framework: C# / .NET 8, NUnit 4, Selenium WebDriver 4.
- Trình duyệt: Google Chrome (headless trong CI).
- Mẫu thiết kế: Page Object Model.
- Pipeline: GitHub Actions.

## Y1 — Thiết lập môi trường & test đầu tiên
Dự án NUnit được thiết lập trong SauceDemo.Tests. Smoke test mở SauceDemo và xác nhận title "Swag Labs". Bằng chứng build/test: tab Actions và artifact TRX của workflow.

## Y2 — Tự động hóa luồng với Selenium
PurchaseFlowTests đăng nhập bằng standard_user, xác nhận trang Products, thêm sản phẩm đầu tiên, kiểm tra badge giỏ hàng và mở Cart.

## Y3 — Chờ tường minh và tình huống thực tế
BasePage sử dụng WebDriverWait để chờ phần tử hiển thị hoặc có thể tương tác. Không sử dụng Thread.Sleep. Workflow được cấu hình thực thi toàn bộ test suite ba lần liên tiếp; kết quả từng lượt được xuất thành TRX trong TestResults/run-1, run-2 và run-3.

## Y4 — OOP & Page Object Model
Các Page Object gồm BasePage, LoginPage, InventoryPage, CartPage và CheckoutPage. Locator được đóng gói trong từng lớp Page; test chỉ gọi hành động và đọc trạng thái nghiệp vụ.

## Y5 — Cấu hình & Data-Driven
appsettings.json lưu BaseUrl, Browser, Headless và timeout. login-cases.json cung cấp 6 trường hợp dữ liệu đăng nhập không hợp lệ; LoginDataDrivenTests nạp bằng System.Text.Json và NUnit TestCaseSource.

## Y6 — Test Runner, báo cáo, logging & chạy song song
BaseTest quản lý vòng đời WebDriver, ghi log bắt đầu/kết thúc test, lưu screenshot khi test lỗi. NUnit fixture được đánh dấu Parallelizable và cấu hình LevelOfParallelism(4). Pipeline xuất TRX và tải artifacts. Số liệu thời gian tuần tự/song song cần được đo trên máy thực tế trước khi điền; không tự tạo số liệu.

## Y7 — Khai thác AI có kiểm soát
docs/AI-REVIEW.md cung cấp prompt và bảng thẩm định GIỮ/BỎ/SỬA. Sinh viên cần lưu ảnh chụp phiên AI thật và ghi lại nguyên văn ít nhất một câu trả lời AI sai đã được kiểm chứng. Không dùng nội dung giả lập thay cho bằng chứng.

## Y8 — Git branch và Pull Request
Nhánh feature/checkout-flow được tạo để bổ sung CheckoutPage và CheckoutFlowTests. Pull Request #1 đã được merge sau khi GitHub Actions chạy thành công.
- PR: https://github.com/0388580298co-dot/asm-m-nnl/pull/1
- Merge commit: e0454ca4fc216273ac01c3e322601cfec9067fd6

## Y9 — CI/CD bằng GitHub Actions
Workflow .github/workflows/tests.yml chạy khi push hoặc pull request vào main, cài .NET 8 và Chrome, restore, build, chạy test ba lượt và tải artifacts.
- CI main thành công: https://github.com/0388580298co-dot/asm-m-nnl/actions/runs/46977300855
- CI PR thành công: https://github.com/0388580298co-dot/asm-m-nnl/actions/runs/46977237702
- Kết quả sau khi bật ba lượt chạy: xem tab Actions và tải artifact TRX.

## Y10 — README & GitHub profile
README đã có hướng dẫn môi trường, lệnh chạy, cấu trúc và liên kết tài liệu. Sinh viên cần tự hoàn thiện mô tả profile, ghim repository và chụp ảnh profile thật.

## Kết luận
Framework và pipeline tự động đã được khởi tạo, build/test thành công trên GitHub Actions và có luồng checkout được merge. Các mục cần sinh viên bổ sung bằng chứng thật gồm thông tin cá nhân, ảnh chụp test chạy 3 lần, ảnh profile, số liệu thời gian tuần tự/song song và phiên thẩm định AI có ghi nhận lỗi thực tế.
