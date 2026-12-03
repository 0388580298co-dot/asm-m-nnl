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