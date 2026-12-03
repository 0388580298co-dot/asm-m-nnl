# ShopMaster – cài đặt và triển khai
## Môi trường
Windows 10/11, .NET 8 SDK, Visual Studio 2022 (ASP.NET and web development), SQL Server Express/Developer hoặc LocalDB.
## Cấu hình
Sửa ConnectionStrings:DefaultConnection trong ShopMaster.Web/appsettings.json. Ví dụ SQL Express: Server=localhost\\SQLEXPRESS;Database=ShopMasterDb;Trusted_Connection=True;TrustServerCertificate=True.
## Chạy
dotnet restore ShopMaster.Web/ShopMaster.Web.csproj
dotnet run --project ShopMaster.Web/ShopMaster.Web.csproj
Lần đầu ứng dụng dùng EF Core EnsureCreated và DbSeeder để tạo schema, role Admin/Customer, tài khoản demo và dữ liệu mẫu.
## Tài khoản demo
admin@shopmaster.local / Admin@12345. Đổi mật khẩu trước khi public.
## Publish
dotnet publish ShopMaster.Web/ShopMaster.Web.csproj -c Release -o ./publish/ShopMaster
Nén publish/ShopMaster thành ZIP để nộp N3.
## SQL
Chạy database/ShopMaster-seed.sql sau lần chạy đầu để bổ sung dữ liệu mẫu. Backup database bằng SQL Server Management Studio để nộp N2.
## VPS
Đặt connection string qua biến môi trường ConnectionStrings__DefaultConnection; bật HTTPS; dùng SQL login có quyền tối thiểu; backup định kỳ; không dùng mật khẩu demo; kiểm tra firewall và log.
