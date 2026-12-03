# asm-m-nnl – .NET coursework repository

Repository currently contains two separate work areas:

## 1. ShopMaster – Assignment Dự án .NET 1
A new ASP.NET Core MVC .NET 8 website with Razor Views, SQL Server/EF Core, Identity roles, product/category management, shopping cart and order management.
- Solution: [ShopMaster.Web/ShopMaster.sln](ShopMaster.Web/ShopMaster.sln)
- Project: [ShopMaster.Web](ShopMaster.Web/)
- Setup guide: [docs/SHOPMASTER-SETUP.md](docs/SHOPMASTER-SETUP.md)
- Test plan: [docs/SHOPMASTER-TEST-PLAN.md](docs/SHOPMASTER-TEST-PLAN.md)

## 2. SauceDemo.Tests – Selenium practice project
The original NUnit + Selenium test automation project remains in the repository and has not been deleted.
- Solution: [SauceDemo.sln](SauceDemo.sln)
- Project: [SauceDemo.Tests](SauceDemo.Tests/)

Choose ShopMaster.sln in Visual Studio when working on Assignment .NET 1. Choose SauceDemo.sln only for the separate Selenium exercise.

> ShopMaster source is an initial implementation. Build and test it on a machine with .NET 8 and SQL Server before claiming it is ready for submission.

## ShopMaster – chức năng cửa hàng

- Trang cửa hàng hỗ trợ tìm kiếm, lọc danh mục, sắp xếp và phân trang 12 sản phẩm/trang.
- Giỏ hàng lưu trong session; cập nhật số lượng có kiểm tra tồn kho.
- Danh sách sản phẩm yêu thích (Wishlist) lưu theo session trình duyệt; thêm/bỏ yêu thích từ thẻ sản phẩm và trang chi tiết.

- Khách hàng đăng nhập có thể xem lịch sử đơn hàng của chính mình.
- Khu vực Admin được bảo vệ bằng role Admin, gồm dashboard phân tích doanh thu, cảnh báo tồn kho, sản phẩm, danh mục và đơn hàng.
- Dashboard Admin hiển thị doanh thu 7 ngày, doanh thu hôm nay, đơn gần đây và cảnh báo tồn kho.

- DbSeeder khởi tạo 7 danh mục và 40 sản phẩm mẫu theo tên; không thêm trùng sản phẩm đã có.
- Tài khoản demo: `admin@shopmaster.local` / `Admin@12345` (chỉ dùng local; hãy đổi mật khẩu trước khi triển khai).

### Chạy website ShopMaster

Mở `ShopMaster.Web/ShopMaster.sln` trong Visual Studio 2022, đặt `ShopMaster.Web` làm Startup Project rồi nhấn F5. Hoặc chạy:

```powershell
dotnet restore ShopMaster.Web/ShopMaster.Web.csproj
dotnet run --project ShopMaster.Web/ShopMaster.Web.csproj
```

Connection string mặc định dùng SQL Server LocalDB. Đảm bảo LocalDB/SQL Server đã cài. Xem [hướng dẫn cài đặt](docs/SHOPMASTER-SETUP.md) và [kế hoạch kiểm thử](docs/SHOPMASTER-TEST-PLAN.md).

> Lưu ý: đây là dự án học tập. Cần chạy build, kiểm thử toàn bộ luồng trên máy có .NET 8 và SQL Server trước khi nộp hoặc triển khai công khai. Chưa tích hợp cổng thanh toán thật, email/SMS, vận chuyển hoặc lưu ảnh lên cloud.
