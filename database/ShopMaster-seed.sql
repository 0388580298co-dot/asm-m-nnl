/* Chạy ứng dụng lần đầu để EnsureCreated tạo schema + Identity + admin. Script này bổ sung dữ liệu demo. */
IF DB_ID(N'ShopMasterDb') IS NULL CREATE DATABASE ShopMasterDb;
GO
USE ShopMasterDb;
GO
IF NOT EXISTS(SELECT 1 FROM dbo.Categories WHERE Name=N'Văn phòng phẩm') INSERT dbo.Categories(Name,Description) VALUES(N'Văn phòng phẩm',N'Đồ dùng học tập và làm việc');
IF NOT EXISTS(SELECT 1 FROM dbo.Categories WHERE Name=N'Đồ công nghệ') INSERT dbo.Categories(Name,Description) VALUES(N'Đồ công nghệ',N'Phụ kiện công nghệ');
GO
DECLARE @s int=(SELECT TOP 1 Id FROM dbo.Categories WHERE Name=N'Văn phòng phẩm');
DECLARE @t int=(SELECT TOP 1 Id FROM dbo.Categories WHERE Name=N'Đồ công nghệ');
IF NOT EXISTS(SELECT 1 FROM dbo.Products WHERE Name=N'Sổ tay cao cấp') INSERT dbo.Products(Name,Description,Price,Stock,ImageUrl,CategoryId,IsActive,CreatedAt) VALUES(N'Sổ tay cao cấp',N'Sổ tay bìa cứng 160 trang.',45000,100,N'https://placehold.co/600x420?text=Notebook',@s,1,GETUTCDATE());
IF NOT EXISTS(SELECT 1 FROM dbo.Products WHERE Name=N'Chuột không dây') INSERT dbo.Products(Name,Description,Price,Stock,ImageUrl,CategoryId,IsActive,CreatedAt) VALUES(N'Chuột không dây',N'Chuột USB tiện dụng.',159000,35,N'https://placehold.co/600x420?text=Mouse',@t,1,GETUTCDATE());
GO