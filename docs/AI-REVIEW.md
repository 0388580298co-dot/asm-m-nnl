# Yêu cầu 7 — Khai thác AI có kiểm soát

Lưu prompt, câu trả lời AI nguyên bản và ảnh chụp màn hình phiên làm việc thật vào screenshots/ai-review/. Nội dung dưới đây là khung kiểm định; không thay thế bằng chứng phiên AI thực tế.

## Prompt
"Đề xuất test case cho chức năng đăng nhập SauceDemo. Chỉ dùng locator xác minh được từ DOM. Ghi bước thực hiện, dữ liệu, kết quả mong đợi và rủi ro. Không dùng Thread.Sleep; dùng WebDriverWait. Đề xuất Page Object theo NUnit và Selenium C#."

## Bảng thẩm định GIỮ / BỎ / SỬA

| Đề xuất | Quyết định | Lý do |
|---|---|---|
| Đăng nhập hợp lệ với standard_user | GIỮ | Bao phủ luồng chính |
| Đăng nhập với locked_out_user | GIỮ | Kiểm tra tài khoản bị khóa |
| Sai mật khẩu | GIỮ | Kiểm tra xác thực thất bại |
| Bỏ trống username | GIỮ | Ca biên dữ liệu đầu vào |
| Dùng Thread.Sleep(5000) | BỎ | Không ổn định, vi phạm Y3; thay bằng WebDriverWait |
| XPath tuyệt đối dài cho nút Login | SỬA | Ưu tiên id ổn định: login-button |
| Chỉ xác nhận URL đổi để kết luận đăng nhập thành công | SỬA | Cần xác nhận trang Products thực sự hiển thị |

## Checklist thẩm định 6 điểm
- [ ] Locator tồn tại trên DOM thực tế.
- [ ] Locator ổn định, ưu tiên id hoặc data-test.
- [ ] Assert đúng nghiệp vụ.
- [ ] Không có Thread.Sleep.
- [ ] Chờ tường minh có timeout hợp lý.
- [ ] Code tuân thủ POM, test không truy cập locator private.

## Bằng chứng AI trả lời sai — cần hoàn thiện
Thực hiện prompt, lưu nguyên văn một đề xuất sai thực tế của AI và ảnh chụp. Điền bảng:

| Nội dung AI sai (trích nguyên văn) | Cách phát hiện | Cách sửa |
|---|---|---|
| [Dán câu trả lời sai thực tế] | Đối chiếu DOM SauceDemo / chạy thử / kiểm tra nghiệp vụ | [Mô tả sửa đổi và kết quả] |

Không tự nhận lỗi giả định là lỗi AI thực tế đã xảy ra.