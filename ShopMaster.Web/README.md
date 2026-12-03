# ShopMaster – Website quản lý bán hàng (.NET 1)
ASP.NET Core MVC .NET 8, Razor Views, Entity Framework Core, SQL Server, ASP.NET Core Identity và Bootstrap 5.

## Chức năng
- Website bán hàng responsive, trang chủ, danh mục, tìm kiếm theo tên/mô tả và sắp xếp giá/tên.
- 44 sản phẩm mẫu (4 sản phẩm ban đầu + 40 sản phẩm bổ sung), 7 danh mục.
- Chi tiết sản phẩm, giỏ hàng Session, checkout, kiểm tra và trừ tồn kho.
- Đăng ký/đăng nhập/đăng xuất; hai role Admin và Customer.
- Admin: dashboard, CRUD sản phẩm/danh mục, quản lý đơn hàng và trạng thái.
- Data Annotations, ModelState, jQuery unobtrusive validation, Anti-forgery token.

## Chạy trên Windows / Visual Studio
1. Cài .NET 8 SDK và SQL Server LocalDB (hoặc SQL Server).
2. Mở `ShopMaster.Web/ShopMaster.sln` trong Visual Studio.
3. Nhấn chuột phải project `ShopMaster.Web` → **Set as Startup Project**.
4. Kiểm tra connection string trong `appsettings.json`.
5. Nhấn **F5**. Lần chạy đầu, ứng dụng tạo database bằng EnsureCreated và tự thêm danh mục/sản phẩm còn thiếu.
   
Hoặc trong thư mục gốc repository chạy:
```powershell
dotnet restore ShopMaster.Web/ShopMaster.Web.csproj
dotnet run --project ShopMaster.Web/ShopMaster.Web.csproj
```

## Tài khoản demo
- Admin: `admin@shopmaster.local`
- Mật khẩu: `Admin@12345`

Đổi mật khẩu demo trước khi triển khai công khai. Đây là tài khoản phục vụ bài tập.

## Ghi chú
Seeder bổ sung dữ liệu theo tên sản phẩm, không xóa dữ liệu hiện có. Nếu website đã tạo database trước đó, chạy lại ứng dụng để tự thêm 40 sản phẩm.
