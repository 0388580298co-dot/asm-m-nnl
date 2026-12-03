# Test plan ShopMaster
| ID | Kiểm thử | Kết quả mong đợi |
|---|---|---|
| TC01 | Đăng ký hợp lệ | Tạo Customer |
| TC02 | Email đã tồn tại | Báo lỗi, không tạo trùng |
| TC03 | Đăng nhập sai | Không đăng nhập |
| TC04 | Customer truy cập Admin | AccessDenied |
| TC05 | Admin truy cập Dashboard | Hiển thị dashboard |
| TC06 | Tạo sản phẩm hợp lệ | Lưu thành công |
| TC07 | Giá âm/thiếu tên | Validation chặn |
| TC08 | Xóa danh mục có sản phẩm | Không cho xóa |
| TC09 | Thêm sản phẩm vào giỏ | Giỏ cập nhật |
| TC10 | Checkout hợp lệ | Tạo đơn, trừ kho |
| TC11 | Kho không đủ | Báo lỗi, không tạo đơn |
| TC12 | Admin đổi trạng thái | Cập nhật thành công |
Ghi PASS/FAIL và ảnh minh chứng sau khi thực thi thật; tài liệu này là test plan, không phải kết quả kiểm thử.
| TC13 | Danh sách sản phẩm có hơn 12 bản ghi | Chỉ hiển thị 12 sản phẩm/trang |
| TC14 | Chuyển trang khi đang lọc | Giữ nguyên từ khóa, danh mục và kiểu sắp xếp |
| TC15 | Khách hàng mở Đơn hàng của tôi | Chỉ thấy đơn thuộc tài khoản hiện tại |
| TC16 | Khách chưa đăng nhập mở Đơn hàng của tôi | Chuyển đến trang đăng nhập |
| TC17 | Tăng số lượng giỏ vượt tồn kho | Không cho cập nhật, giữ số lượng cũ |
| TC18 | Sản phẩm bị ngừng bán trong giỏ | Không cho đặt hàng |
| TC19 | Mở website trên màn hình điện thoại | Bố cục không tràn ngang, thao tác được |
| TC20 | Thêm sản phẩm vào yêu thích | Sản phẩm xuất hiện trong trang yêu thích |
| TC21 | Bấm yêu thích lần nữa | Sản phẩm bị bỏ khỏi danh sách |
| TC22 | Xóa sản phẩm khỏi trang yêu thích | Sản phẩm biến mất khỏi danh sách |
| TC23 | Yêu thích sản phẩm đã ngừng bán | Không hiển thị sản phẩm ngừng bán trong danh sách |
| TC24 | Admin mở Dashboard | Hiển thị số liệu sản phẩm, đơn hàng và doanh thu |
| TC25 | Dashboard có đơn hoàn tất trong 7 ngày | Biểu đồ hiển thị doanh thu theo ngày |
| TC26 | Dashboard có sản phẩm tồn kho thấp | Hiển thị đúng số sản phẩm sắp hết và hết hàng |
| TC27 | Dashboard chưa có đơn hàng | Hiển thị thông báo chưa có đơn, không lỗi trang |
| TC28 | Đăng nhập sai liên tiếp quá giới hạn | Tài khoản bị khóa tạm thời theo cấu hình Identity |
| TC29 | Gửi nhiều yêu cầu đăng nhập trong 1 phút từ cùng IP | Bị giới hạn tốc độ với HTTP 429 khi vượt ngưỡng |
| TC30 | Kiểm tra cookie đăng nhập và session trên HTTPS | Cookie HttpOnly, Secure và SameSite phù hợp |
| TC31 | Đặt hàng khi tồn kho đã giảm ở phiên khác | Không tạo đơn; giỏ hàng được yêu cầu cập nhật |
| TC32 | Hai yêu cầu mua cùng lúc tranh sản phẩm tồn kho thấp | Không bán vượt tồn kho; giao dịch không tạo đơn dở dang |
| TC33 | Admin hủy đơn chưa hủy | Tồn kho được hoàn lại đúng một lần |
| TC34 | Admin thử chuyển đơn đã hủy sang trạng thái khác | Từ chối thao tác; tồn kho không bị cộng/trừ lần nữa |
| TC35 | Xóa đơn đã hủy | Không hoàn kho lần thứ hai |
