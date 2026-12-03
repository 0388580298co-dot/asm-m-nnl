# ShopMaster – Website quản lý bán hàng (.NET 1)
ASP.NET Core MVC .NET 8, Razor Views, Entity Framework Core, SQL Server, ASP.NET Core Identity và Bootstrap 5.
## Chức năng
- Đăng ký/đăng nhập/đăng xuất; hai role Admin và Customer.
- CRUD sản phẩm và danh mục; quản lý đơn hàng và trạng thái.
- Cửa hàng, tìm kiếm/lọc, chi tiết sản phẩm, giỏ hàng Session, checkout, trừ tồn kho.
- Dashboard đếm sản phẩm, danh mục, đơn hàng và doanh thu đơn hoàn tất.
- Data Annotations, ModelState, jQuery unobtrusive validation, Anti-forgery token.
## Chạy
Yêu cầu .NET 8 SDK và SQL Server LocalDB/SQL Server. Sửa connection string trong appsettings.json nếu cần.
Từ thư mục repo chạy: dotnet restore ShopMaster.Web/ShopMaster.Web.csproj ; dotnet run --project ShopMaster.Web/ShopMaster.Web.csproj
Lần chạy đầu EnsureCreated tạo database và DbSeeder thêm dữ liệu mẫu.
Tài khoản demo: admin@shopmaster.local / Admin@12345 (đổi mật khẩu trước khi triển khai công khai).
## Lưu ý
Bản khởi tạo cần được build/test trên máy phát triển trước khi nộp. Cần cấu hình secrets, HTTPS, backup và triển khai SQL Server trên VPS.
