# SauceDemo Advanced Test Automation (.NET)

![CI](https://github.com/0388580298co-dot/asm-m-nnl/actions/workflows/tests.yml/badge.svg)

Framework kiểm thử tự động website [SauceDemo](https://www.saucedemo.com/) bằng **.NET 8, NUnit 4 và Selenium WebDriver**.

## Công nghệ
- C# / .NET 8
- NUnit 4 và NUnit3TestAdapter
- Selenium WebDriver 4
- Chrome / Chrome Headless
- GitHub Actions

## Cấu trúc
```text
.
├── .github/workflows/tests.yml
├── SauceDemo.Tests/
│   ├── Configuration/
│   ├── Infrastructure/
│   ├── Pages/
│   ├── TestData/
│   ├── Tests/
│   ├── appsettings.json
│   └── SauceDemo.Tests.csproj
├── docs/
└── README.md
```

## Yêu cầu
- .NET SDK 8
- Google Chrome
- Internet để truy cập SauceDemo và để Selenium Manager tải driver tương thích nếu cần.

## Chạy kiểm thử
Tại thư mục gốc repository:

```bash
dotnet restore SauceDemo.Tests/SauceDemo.Tests.csproj
dotnet build SauceDemo.Tests/SauceDemo.Tests.csproj
dotnet test SauceDemo.Tests/SauceDemo.Tests.csproj
```

Mặc định Chrome chạy headless theo cấu hình trong appsettings.json. Đổi Headless thành false để xem trình duyệt.

## Báo cáo
```bash
dotnet test SauceDemo.Tests/SauceDemo.Tests.csproj --logger "trx;LogFileName=tests.trx"
```

Khi test thất bại, framework tự lưu ảnh màn hình trong thư mục screenshots thuộc working directory của test.

## Nguyên tắc thiết kế
- Page Object Model: locator được giữ private trong từng Page.
- Chờ tường minh bằng WebDriverWait; không sử dụng Thread.Sleep.
- Dữ liệu đăng nhập được đọc từ JSON qua TestCaseSource.
- Mỗi test có WebDriver riêng; fixture có thể chạy song song.

## Bằng chứng assignment
Ảnh chạy thực tế 3 lần, kết quả CI xanh/đỏ, Pull Request đã merge và ảnh GitHub profile cần được bổ sung sau khi thực hiện trên môi trường thật. Không dùng ảnh minh họa giả làm bằng chứng.

## Tài liệu assignment
- Báo cáo: [docs/ASSIGNMENT-REPORT.md](docs/ASSIGNMENT-REPORT.md)
- Thẩm định AI: [docs/AI-REVIEW.md](docs/AI-REVIEW.md)
- Kết quả CI và bằng chứng: [docs/CI-RESULTS.md](docs/CI-RESULTS.md)

CI hiện cấu hình chạy toàn bộ suite 3 lần liên tiếp trên mỗi push/PR vào main và lưu TRX artifacts. Xem tab Actions để kiểm tra lần chạy mới nhất.
