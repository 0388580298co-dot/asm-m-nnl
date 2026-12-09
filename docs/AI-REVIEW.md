# Yêu cầu 7 — Khai thác AI có kiểm soát

> Nguyên tắc: **AI soạn, người duyệt.** Mọi mục dưới đây phải được đối chiếu với trang thật
> (https://www.saucedemo.com/) trước khi nộp. Ô đánh dấu `TODO(SV)` là phần sinh viên PHẢI tự làm/xác nhận
> bằng bằng chứng thật — không điền giả.

## 1. Prompt đã dùng
```text
Bạn là kỹ sư kiểm thử. Hãy đề xuất bộ test case cho chức năng ĐĂNG NHẬP của https://www.saucedemo.com/.
Mỗi ca gồm: mã, bước thực hiện, dữ liệu, kết quả mong đợi, loại (thường/biên/lỗi).
Ràng buộc: chỉ dùng locator có thật trong DOM (id hoặc data-test); không Thread.Sleep, dùng WebDriverWait;
đề xuất Page Object bằng C# NUnit + Selenium 4. Nếu không chắc về một locator hay thông báo lỗi, hãy nói rõ.
```
Lưu nguyên văn câu trả lời AI + ảnh chụp phiên làm việc vào `screenshots/ai-review/` (TODO(SV)).

## 2. Bảng chọn lọc GIỮ / BỎ / SỬA
Cột “Quyết định” là đề xuất ban đầu; sinh viên rà lại với đầu ra AI thật của mình.

| # | Ca AI đề xuất | Quyết định | Lý do |
|---|---|---|---|
| 1 | standard_user + secret_sauce → vào trang Products | GIỮ | Luồng chính; đã có trong `login-cases.json` |
| 2 | locked_out_user → báo bị khóa | GIỮ | Ca lỗi nghiệp vụ đặc trưng của SauceDemo |
| 3 | Sai mật khẩu | GIỮ | Xác thực thất bại |
| 4 | Bỏ trống username / password / cả hai | GIỮ | Validation đầu vào |
| 5 | STANDARD_USER (viết hoa) | SỬA | Chuyển thành ca biên “phân biệt hoa thường”, mong đợi **lỗi** chứ không phải thành công |
| 6 | Username 256 ký tự | GIỮ | Ca biên độ dài (sinh bằng `generateUsernameLength`) |
| 7 | Chờ 5 giây bằng `Thread.Sleep(5000)` sau khi bấm Login | BỎ | Vi phạm Y3; thay bằng `WebDriverWait` (`WaitForUrlContains`) |
| 8 | XPath tuyệt đối `/html/body/div/div/...` cho nút Login | SỬA | Dễ vỡ; dùng `By.Id("login-button")` |
| 9 | Chỉ kiểm tra URL đổi là “đăng nhập thành công” | SỬA | Phải xác nhận tiêu đề “Products” và có sản phẩm hiển thị |
| 10 | Tấn công SQL injection / brute-force 1000 lần | BỎ | Ngoài phạm vi, site demo công khai không cho phép tải/tấn công |
| 11 | Đăng nhập bằng Facebook/Google | BỎ | Chức năng không tồn tại trên SauceDemo |
| 12 | Kiểm tra “Quên mật khẩu” | BỎ | Không có link/chức năng này trên trang |

Số ca BỎ ≥ 3 (#7, #10, #11, #12). Thay bằng ca AI thật của bạn nếu khác.

## 3. Checklist thẩm định 6 điểm (chạy cho Page Object / test do AI sinh)
Đánh dấu sau khi tự kiểm tra, ghi vào báo cáo:
- [ ] 1. Locator tồn tại trong DOM thật (mở DevTools / chạy thử).
- [ ] 2. Locator ổn định (id / data-test, không XPath dài).
- [ ] 3. Assert đúng nghiệp vụ (đúng thông báo, đúng trang).
- [ ] 4. Không có `Thread.Sleep` (`grep -rn "Thread.Sleep" --include=*.cs .` phải rỗng).
- [ ] 5. Chờ tường minh với timeout hợp lý (lấy từ `appsettings.json`).
- [ ] 6. Tuân thủ POM: locator private trong Page, test không đụng locator.

## 4. Lần AI trả lời SAI (BẮT BUỘC, TODO(SV))
Chỉ ghi lỗi **thực sự xảy ra** trong phiên của bạn (locator bịa / Assert sai nghiệp vụ / Thread.Sleep…).

| Nội dung AI sai (trích nguyên văn) | Vì sao sai / cách phát hiện | Cách sửa & kết quả |
|---|---|---|
| TODO(SV): dán đúng câu/đoạn code AI đã đưa | VD: locator `#login_btn` không có trong DOM → `NoSuchElement`/timeout; phát hiện khi chạy thử hoặc Inspect | VD: đổi sang `#login-button`, test xanh (kèm ảnh) |

Gợi ý nơi AI hay sai trên SauceDemo: locator bịa (`#loginButton`), quên tiền tố `Epic sadface:` trong
thông báo lỗi, cho rằng `locked_out_user` đăng nhập được, dùng id cũ thay cho `data-test`.
